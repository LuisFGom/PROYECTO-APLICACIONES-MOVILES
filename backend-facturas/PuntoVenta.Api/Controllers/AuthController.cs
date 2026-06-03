using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using PuntoVenta.Application.DTOs;
using PuntoVenta.Application.Features.Usuarios.Commands;
using PuntoVenta.Application.Features.Usuarios.Queries;
using PuntoVenta.Application.Interfaces;
using PuntoVenta.Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly IUnitOfWork _unitOfWork;

        public AuthController(IMediator mediator, IUnitOfWork unitOfWork)
        {
            _mediator = mediator;
            _unitOfWork = unitOfWork;
        }

        /// <summary>
        /// Login de usuario con correo y contraseña
        /// </summary>
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto loginDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var query = new LoginQuery
            {
                Email = loginDto.Email,
                Contrasena = loginDto.Contrasena
            };

            var result = await _mediator.Send(query);

            if (!result.Exitoso)
            {
                // Return 400 (BadRequest) for login failures instead of 401
                // This prevents the frontend from showing "Session Expired"
                return BadRequest(new
                {
                    exitoso = false,
                    mensaje = result.Mensaje
                });
            }

            return Ok(result);
        }

        /// <summary>
        /// Debug: Verificar usuario admin
        /// </summary>
        [HttpGet("debug/admin")]
        public async Task<IActionResult> DebugAdmin()
        {
            try
            {
                var usuario = await _unitOfWork.Usuarios.GetByCorreoAsync("admin@test.com");
                if (usuario == null)
                {
                    return Ok(new { mensaje = "Usuario admin no encontrado" });
                }

                return Ok(new
                {
                    id = usuario.Id,
                    email = usuario.Email,
                    nombreUsuario = usuario.NombreUsuario,
                    nombre = usuario.Nombre,
                    activo = usuario.Activo,
                    rolNombre = usuario.RolNombre,
                    passwordHashExists = !string.IsNullOrEmpty(usuario.PasswordHash),
                    passwordHashLength = usuario.PasswordHash?.Length ?? 0,
                    passwordHashPreview = usuario.PasswordHash?.Substring(0, Math.Min(50, usuario.PasswordHash?.Length ?? 0)) ?? ""
                });
            }
            catch (Exception ex)
            {
                return Ok(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Registro de nuevo usuario (permitir auto-registro con rol defecto)
        /// </summary>
        [HttpPost("registro")]
        [AllowAnonymous]
        public async Task<IActionResult> Registro([FromBody] CreateUsuarioDto createUsuarioDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                // Buscar o crear el rol "defecto"
                var roles = await _unitOfWork.Roles.GetAllAsync();
                var rolDefecto = roles.FirstOrDefault(r => r.Nombre.Equals("Defecto", StringComparison.OrdinalIgnoreCase));
                
                if (rolDefecto == null)
                {
                    // Si no existe, crear el rol "defecto"
                    rolDefecto = new Rol
                    {
                        Nombre = "Defecto",
                        Descripcion = "Rol por defecto para nuevos usuarios",
                        Activo = true,
                        FechaCreacion = DateTime.UtcNow,
                        Permisos = new List<string> { }
                    };
                    await _unitOfWork.Roles.AddAsync(rolDefecto);
                    await _unitOfWork.SaveChangesAsync();
                }

                var command = new CreateUsuarioCommand
                {
                    NombreUsuario = createUsuarioDto.NombreUsuario,
                    Email = createUsuarioDto.Email,
                    Nombre = createUsuarioDto.Nombre,
                    Apellido = createUsuarioDto.Apellido,
                    Contrasena = createUsuarioDto.Contrasena,
                    RolId = rolDefecto.Id
                };

                var resultado = await _mediator.Send(command);

                return CreatedAtAction(nameof(Login), new
                {
                    exitoso = true,
                    mensaje = "Usuario creado exitosamente",
                    usuarioId = resultado
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    exitoso = false,
                    mensaje = ex.Message
                });
            }
        }

        /// <summary>
        /// Registro híbrido: crea usuario y cliente en una sola llamada (auto-registro)
        /// </summary>
        [HttpPost("registro-hibrido")]
        [AllowAnonymous]
        public async Task<IActionResult> RegistroHibrido([FromBody] RegisterHibridoDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                // 0. Validar que el documento no esté ya registrado en clientes
                var clienteConDocumento = await _unitOfWork.Clientes.GetByDocumentoAsync(dto.Documento);
                if (clienteConDocumento != null)
                    return BadRequest(new { exitoso = false, mensaje = "Ya existe un cliente registrado con ese número de cédula." });

                await _unitOfWork.BeginTransactionAsync();

                // 1. Buscar o crear el rol "Defecto"
                var roles = await _unitOfWork.Roles.GetAllAsync();
                var rolDefecto = roles.FirstOrDefault(r => r.Nombre.Equals("Defecto", StringComparison.OrdinalIgnoreCase));

                if (rolDefecto == null)
                {
                    rolDefecto = new Rol
                    {
                        Nombre = "Defecto",
                        Descripcion = "Rol por defecto para nuevos usuarios",
                        Activo = true,
                        FechaCreacion = DateTime.UtcNow,
                        Permisos = new List<string>()
                    };
                    await _unitOfWork.Roles.AddAsync(rolDefecto);
                    await _unitOfWork.SaveChangesAsync();
                }

                // 2. Crear usuario
                var createUserCmd = new CreateUsuarioCommand
                {
                    NombreUsuario = dto.NombreUsuario,
                    Email = dto.Email,
                    Nombre = dto.Nombre,
                    Apellido = dto.Apellido,
                    Contrasena = dto.Contrasena,
                    RolId = rolDefecto.Id
                };
                var userId = await _mediator.Send(createUserCmd);

                // 3. Crear cliente asociado al usuario
                var cliente = new Cliente
                {
                    Nombre = dto.Nombre,
                    Apellido = dto.Apellido,
                    Documento = dto.Documento,
                    Direccion = dto.Direccion,
                    Telefono = dto.Telefono,
                    Email = dto.Email,
                    Activo = true,
                    FechaCreacion = DateTime.UtcNow,
                    Saldo = 0,
                    UserId = userId
                };
                await _unitOfWork.Clientes.AddAsync(cliente);
                await _unitOfWork.SaveChangesAsync();

                await _unitOfWork.CommitTransactionAsync();

                return Ok(new
                {
                    exitoso = true,
                    usuarioId = userId,
                    clienteId = cliente.Id,
                    mensaje = "Registro exitoso"
                });
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException dbEx)
                when (dbEx.InnerException is Npgsql.PostgresException pgEx && pgEx.SqlState == "23505")
            {
                await _unitOfWork.RollbackTransactionAsync();
                if (pgEx.ConstraintName == "IX_clientes_Documento")
                    return BadRequest(new { exitoso = false, mensaje = "Ya existe un cliente registrado con ese número de cédula." });
                return BadRequest(new { exitoso = false, mensaje = "Ya existe un registro con esos datos. Intente con datos diferentes." });
            }
            catch (Exception ex)
            {
                await _unitOfWork.RollbackTransactionAsync();
                return BadRequest(new { exitoso = false, mensaje = ex.Message });
            }
        }

        /// <summary>
        /// Setup inicial - Crea el rol Administrador y el primer usuario admin
        /// Solo funciona si no hay usuarios en el sistema
        /// </summary>
        [HttpPost("setup")]
        public async Task<IActionResult> Setup([FromBody] SetupInicialDto setupDto)
        {
            try
            {
                // Verificar si ya existen usuarios
                var usuarios = await _unitOfWork.Usuarios.GetAllAsync();
                if (usuarios.Any())
                {
                    return BadRequest(new
                    {
                        exitoso = false,
                        mensaje = "El sistema ya tiene usuarios configurados. No se puede ejecutar el setup inicial."
                    });
                }

                // Crear rol Administrador si no existe
                var roles = await _unitOfWork.Roles.GetAllAsync();
                Rol rolAdmin;
                
                if (!roles.Any(r => r.Nombre == "Administrador"))
                {
                    rolAdmin = new Rol
                    {
                        Nombre = "Administrador",
                        Descripcion = "Administrador del sistema con acceso total",
                        Activo = true,
                        FechaCreacion = DateTime.UtcNow,
                        Permisos = new List<string> { "todos" }
                    };
                    await _unitOfWork.Roles.AddAsync(rolAdmin);
                    await _unitOfWork.SaveChangesAsync();
                }
                else
                {
                    rolAdmin = roles.First(r => r.Nombre == "Administrador");
                }

                // Crear usuario administrador
                var command = new CreateUsuarioCommand
                {
                    NombreUsuario = setupDto.NombreUsuario ?? "admin",
                    Email = setupDto.Email,
                    Nombre = setupDto.Nombre ?? "Administrador",
                    Contrasena = setupDto.Contrasena,
                    RolId = rolAdmin.Id
                };

                await _mediator.Send(command);

                return Ok(new
                {
                    exitoso = true,
                    mensaje = "Setup inicial completado. Usuario administrador creado exitosamente.",
                    usuario = new
                    {
                        email = setupDto.Email,
                        nombreUsuario = setupDto.NombreUsuario ?? "admin",
                        rol = "Administrador"
                    }
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    exitoso = false,
                    mensaje = $"Error en el setup inicial: {ex.Message}"
                });
            }
        }

        /// <summary>
        /// Crear roles adicionales (solo funciona después del setup inicial)
        /// </summary>
        [HttpPost("crear-rol")]
        public async Task<IActionResult> CrearRol([FromBody] CrearRolDto rolDto)
        {
            try
            {
                // Verificar si existe el rol
                var roles = await _unitOfWork.Roles.GetAllAsync();
                if (roles.Any(r => r.Nombre.Equals(rolDto.Nombre, StringComparison.OrdinalIgnoreCase)))
                {
                    return BadRequest(new
                    {
                        exitoso = false,
                        mensaje = $"El rol '{rolDto.Nombre}' ya existe."
                    });
                }

                var nuevoRol = new Rol
                {
                    Nombre = rolDto.Nombre,
                    Descripcion = rolDto.Descripcion ?? $"Rol de {rolDto.Nombre}",
                    Activo = true,
                    FechaCreacion = DateTime.UtcNow,
                    Permisos = rolDto.Permisos ?? new List<string>()
                };

                await _unitOfWork.Roles.AddAsync(nuevoRol);
                await _unitOfWork.SaveChangesAsync();

                return Ok(new
                {
                    exitoso = true,
                    mensaje = $"Rol '{rolDto.Nombre}' creado exitosamente.",
                    rol = new
                    {
                        id = nuevoRol.Id,
                        nombre = nuevoRol.Nombre,
                        descripcion = nuevoRol.Descripcion
                    }
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    exitoso = false,
                    mensaje = $"Error al crear rol: {ex.Message}"
                });
            }
        }

        /// <summary>
        /// Cambiar contraseña del usuario autenticado
        /// </summary>
        [HttpPost("cambiar-contrasena")]
        [Authorize]
        public async Task<IActionResult> CambiarContrasena([FromBody] CambiarContrasenaDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var usuario = await _unitOfWork.Usuarios.GetByIdAsync(dto.UsuarioId);
                if (usuario == null)
                    return NotFound(new { exitoso = false, mensaje = "Usuario no encontrado." });

                bool contrasenaValida = BCrypt.Net.BCrypt.EnhancedVerify(dto.ContrasenaActual, usuario.PasswordHash, BCrypt.Net.HashType.SHA384);
                if (!contrasenaValida)
                    return BadRequest(new { exitoso = false, mensaje = "La contraseña actual es incorrecta." });

                usuario.PasswordHash = BCrypt.Net.BCrypt.EnhancedHashPassword(dto.NuevaContrasena, BCrypt.Net.HashType.SHA384);
                await _unitOfWork.Usuarios.UpdateAsync(usuario);
                await _unitOfWork.SaveChangesAsync();

                return Ok(new { exitoso = true, mensaje = "Contraseña actualizada correctamente." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { exitoso = false, mensaje = ex.Message });
            }
        }
    }
}

/// <summary>
/// DTO para cambiar contraseña
/// </summary>
public class CambiarContrasenaDto
{
    [Required]
    public int UsuarioId { get; set; }

    [Required(ErrorMessage = "La contraseña actual es requerida")]
    public string ContrasenaActual { get; set; } = string.Empty;

    [Required(ErrorMessage = "La nueva contraseña es requerida")]
    [MinLength(6, ErrorMessage = "La contraseña debe tener al menos 6 caracteres")]
    [MaxLength(16, ErrorMessage = "La contraseña no puede tener más de 16 caracteres")]
    public string NuevaContrasena { get; set; } = string.Empty;
}

/// <summary>
/// DTO para el setup inicial del sistema
/// </summary>
public class SetupInicialDto
{
    [Required(ErrorMessage = "El email es requerido")]
    [EmailAddress(ErrorMessage = "Email no válido")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es requerida")]
    [MinLength(6, ErrorMessage = "La contraseña debe tener al menos 6 caracteres")]
    public string Contrasena { get; set; } = string.Empty;

    public string? NombreUsuario { get; set; }
    public string? Nombre { get; set; }
}

/// <summary>
/// DTO para crear un nuevo rol
/// </summary>
public class CrearRolDto
{
    [Required(ErrorMessage = "El nombre del rol es requerido")]
    public string Nombre { get; set; } = string.Empty;
    
    public string? Descripcion { get; set; }
    public List<string>? Permisos { get; set; }
}

