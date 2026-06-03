using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Application.DTOs;
using PuntoVenta.Application.Features.Usuarios.Commands;
using PuntoVenta.Application.Interfaces;
using PuntoVenta.Application.Services;
using PuntoVenta.Domain.Entities;
using System.Security.Claims;

namespace PuntoVenta.Api.Controllers
{
    // Reutiliza ActualizarImagenDto definida en ProductController.cs
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class UsuariosController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMediator _mediator;
        private readonly IEmailValidationService _emailValidationService;

        public UsuariosController(IUnitOfWork unitOfWork, IMediator mediator, IEmailValidationService emailValidationService)
        {
            _unitOfWork = unitOfWork;
            _mediator = mediator;
            _emailValidationService = emailValidationService;
        }

        /// <summary>
        /// Obtener todos los usuarios (solo administrador)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetUsuarios(
            [FromQuery] int page = 1,
            [FromQuery] int limit = 30,
            [FromQuery] string? search = null)
        {
            try
            {
                if (page < 1) page = 1;
                if (limit < 1) limit = 30;
                if (limit > 200) limit = 200;
                var skip = (page - 1) * limit;

                var query = _unitOfWork.Usuarios
                    .AsQueryable()
                    .Where(u => u.Activo);

                if (!string.IsNullOrWhiteSpace(search))
                {
                    var term = search.Trim().ToLower();
                    query = query.Where(u =>
                        EF.Functions.ILike(u.NombreUsuario, $"%{term}%") ||
                        EF.Functions.ILike(u.Nombre ?? "", $"%{term}%") ||
                        EF.Functions.ILike(u.Apellido ?? "", $"%{term}%") ||
                        EF.Functions.ILike(u.Email ?? "", $"%{term}%"));
                }

                var total = await query.CountAsync();
                var usuariosDto = await query
                    .OrderByDescending(u => u.FechaCreacion)
                    .Skip(skip)
                    .Take(limit)
                    .Select(u => new UsuarioResponseDto
                {
                    Id = u.Id,
                    NombreUsuario = u.NombreUsuario,
                    Cedula = u.NombreUsuario, // Alias para el frontend
                    Email = u.Email,
                    Correo = u.Email, // Alias para el frontend
                    Nombre = u.Nombre,
                    Apellido = u.Apellido,
                    Activo = u.Activo,
                    FechaBloqueo = u.FechaBloqueo,
                    FechaCreacion = u.FechaCreacion,
                    FechaUltimoLogin = u.FechaUltimoLogin,
                    RolId = u.RolId,
                    RolNombre = u.RolNombre,
                    ImagenUrl = u.ImagenUrl
                }).ToListAsync();

                return Ok(new PagedResponseDto<UsuarioResponseDto>
                {
                    Total = total,
                    Page = page,
                    Limit = limit,
                    Data = usuariosDto
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>
        /// Obtener usuario por ID (solo administrador)
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetUsuario(int id)
        {
            try
            {
                var usuario = await _unitOfWork.Usuarios.GetByIdAsync(id);
                if (usuario == null)
                {
                    return NotFound(new { mensaje = "Usuario no encontrado" });
                }

                var usuarioDto = new UsuarioResponseDto
                {
                    Id = usuario.Id,
                    NombreUsuario = usuario.NombreUsuario,
                    Cedula = usuario.NombreUsuario, // Alias para el frontend
                    Email = usuario.Email,
                    Correo = usuario.Email, // Alias para el frontend
                    Nombre = usuario.Nombre,
                    Apellido = usuario.Apellido,
                    Activo = usuario.Activo,
                    FechaBloqueo = usuario.FechaBloqueo,
                    FechaCreacion = usuario.FechaCreacion,
                    FechaUltimoLogin = usuario.FechaUltimoLogin,
                    RolId = usuario.RolId,
                    RolNombre = usuario.RolNombre,
                    ImagenUrl = usuario.ImagenUrl
                };

                return Ok(usuarioDto);
            }
            catch (Exception ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>
        /// Crear nuevo usuario (solo administrador)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateUsuario([FromBody] CreateUsuarioRequestDto createDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                // Verificar que el rol existe
                var rol = await _unitOfWork.Roles.GetByIdAsync(createDto.RolId);
                if (rol == null)
                {
                    return BadRequest(new { mensaje = "El rol especificado no existe" });
                }

                // Validar que el email es único si se proporciona
                var email = createDto.Email ?? createDto.Correo;
                if (!string.IsNullOrWhiteSpace(email))
                {
                    var isEmailUnique = await _emailValidationService.IsEmailUniqueAsync(email);
                    if (!isEmailUnique)
                    {
                        var owner = await _emailValidationService.GetEmailOwnerAsync(email);
                        return BadRequest(new { message = $"El correo ya está registrado por: {owner}" });
                    }
                }

                var command = new CreateUsuarioCommand
                {
                    NombreUsuario = createDto.NombreUsuario ?? createDto.Cedula ?? "",
                    Email = createDto.Email ?? createDto.Correo ?? "",
                    Nombre = createDto.Nombre ?? "",
                    Apellido = createDto.Apellido ?? "",
                    Contrasena = createDto.Contrasena ?? "",
                    RolId = createDto.RolId
                };

                var resultado = await _mediator.Send(command);

                return CreatedAtAction(nameof(GetUsuario), new { id = resultado }, new
                {
                    exitoso = true,
                    mensaje = "Usuario creado exitosamente",
                    usuarioId = resultado
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>
        /// Actualizar usuario (solo administrador)
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUsuario(int id, [FromBody] UpdateUsuarioDto updateUsuarioDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var usuario = await _unitOfWork.Usuarios.GetByIdAsync(id);
                if (usuario == null)
                {
                    return NotFound(new { mensaje = "Usuario no encontrado" });
                }

                // Validar que el email es único si se proporciona y es diferente
                if (!string.IsNullOrEmpty(updateUsuarioDto.Email) && 
                    updateUsuarioDto.Email != usuario.Email)
                {
                    var isEmailUnique = await _emailValidationService.IsEmailUniqueAsync(
                        updateUsuarioDto.Email, 
                        excludeUserId: id
                    );
                    if (!isEmailUnique)
                    {
                        var owner = await _emailValidationService.GetEmailOwnerAsync(updateUsuarioDto.Email);
                        return BadRequest(new { message = $"El correo ya está registrado por: {owner}" });
                    }
                }

                if (!string.IsNullOrEmpty(updateUsuarioDto.Nombre))
                    usuario.Nombre = updateUsuarioDto.Nombre;

                if (!string.IsNullOrEmpty(updateUsuarioDto.Apellido))
                    usuario.Apellido = updateUsuarioDto.Apellido;

                if (!string.IsNullOrEmpty(updateUsuarioDto.Email))
                    usuario.Email = updateUsuarioDto.Email;

                if (updateUsuarioDto.RolId.HasValue)
                {
                    var rol = await _unitOfWork.Roles.GetByIdAsync(updateUsuarioDto.RolId.Value);
                    if (rol == null)
                        return BadRequest(new { mensaje = "Rol no válido" });
                    
                    usuario.RolId = updateUsuarioDto.RolId.Value;
                    usuario.RolNombre = rol.Nombre;
                }

                if (updateUsuarioDto.Activo.HasValue)
                    usuario.Activo = updateUsuarioDto.Activo.Value;

                await _unitOfWork.Usuarios.UpdateAsync(usuario);
                await _unitOfWork.SaveChangesAsync();

                return Ok(new { mensaje = "Usuario actualizado exitosamente" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>
        /// Actualizar imagen de perfil del usuario
        /// </summary>
        [HttpPatch("{id}/imagen")]
        public async Task<IActionResult> ActualizarImagenUsuario(int id, [FromBody] ActualizarImagenDto dto)
        {
            // Solo el propio usuario o un admin puede cambiar su imagen
            var callerIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var callerRole = User.FindFirst(ClaimTypes.Role)?.Value ?? "";
            if (!int.TryParse(callerIdStr, out var callerId))
                return Unauthorized();
            if (callerId != id && !callerRole.Contains("Admin"))
                return Forbid();

            var usuario = await _unitOfWork.Usuarios.GetByIdAsync(id);
            if (usuario == null) return NotFound(new { mensaje = "Usuario no encontrado" });
            usuario.ImagenUrl = dto.ImagenUrl;
            await _unitOfWork.Usuarios.UpdateAsync(usuario);
            await _unitOfWork.SaveChangesAsync();
            return Ok(new { imagenUrl = usuario.ImagenUrl });
        }

        /// <summary>
        /// Desactivar usuario (soft delete) y registrar la eliminación
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUsuario(int id, [FromQuery] string? motivo = null)
        {
            try
            {
                var usuario = await _unitOfWork.Usuarios.GetByIdAsync(id);
                if (usuario == null)
                {
                    return NotFound(new { mensaje = "Usuario no encontrado" });
                }

                // Obtener información del administrador que realiza la eliminación
                var adminId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var adminNombre = User.FindFirst(ClaimTypes.Name)?.Value ?? "Administrador";

                // Registrar la eliminación
                var eliminacion = new EliminacionUsuario
                {
                    UsuarioEliminadoId = usuario.Id,
                    CedulaUsuarioEliminado = usuario.NombreUsuario,
                    NombreUsuarioEliminado = usuario.Nombre,
                    EmailUsuarioEliminado = usuario.Email,
                    RolUsuarioEliminado = usuario.RolNombre,
                    AdministradorId = int.TryParse(adminId, out int aid) ? aid : 0,
                    NombreAdministrador = adminNombre,
                    FechaEliminacion = DateTime.UtcNow,
                    MotivoEliminacion = motivo,
                    TipoEliminacion = "Desactivación",
                    IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                };

                await _unitOfWork.EliminacionesUsuarios.AddAsync(eliminacion);

                // Desactivar el usuario
                usuario.Activo = false;
                await _unitOfWork.Usuarios.UpdateAsync(usuario);
                await _unitOfWork.SaveChangesAsync();

                return Ok(new { mensaje = "Usuario desactivado exitosamente" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>
        /// Desbloquear usuario bloqueado por intentos fallidos
        /// </summary>
        [HttpPost("{id}/desbloquear")]
        public async Task<IActionResult> DesbloquearUsuario(int id)
        {
            try
            {
                var usuario = await _unitOfWork.Usuarios.GetByIdAsync(id);
                if (usuario == null)
                {
                    return NotFound(new { mensaje = "Usuario no encontrado" });
                }

                usuario.FechaBloqueo = null;
                usuario.RazonBloqueo = string.Empty;
                await _unitOfWork.Usuarios.UpdateAsync(usuario);

                // Reiniciar intentos de login
                if (!string.IsNullOrEmpty(usuario.Email))
                {
                    await _unitOfWork.IntentosLogin.ReiniciarIntentosAsync(usuario.Email);
                }

                await _unitOfWork.SaveChangesAsync();

                return Ok(new { mensaje = "Usuario desbloqueado exitosamente" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>
        /// Buscar usuarios por término
        /// </summary>
        [HttpGet("buscar/{termino}")]
        public async Task<IActionResult> BuscarUsuarios(string termino)
        {
            try
            {
                var usuarios = await _unitOfWork.Usuarios.GetAllAsync();
                var resultado = usuarios.Where(u =>
                    (!string.IsNullOrEmpty(u.Nombre) && u.Nombre.Contains(termino, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(u.Email) && u.Email.Contains(termino, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(u.NombreUsuario) && u.NombreUsuario.Contains(termino, StringComparison.OrdinalIgnoreCase))
                ).ToList();

                return Ok(resultado);
            }
            catch (Exception ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        /// <summary>
        /// Verifica si un email es único en el sistema (usuarios y clientes)
        /// </summary>
        [HttpPost("check-email")]
        [AllowAnonymous]
        public async Task<ActionResult<object>> CheckEmailUnique([FromBody] EmailCheckRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request?.Email))
                {
                    return BadRequest(new { message = "El email es requerido" });
                }

                var isUnique = await _emailValidationService.IsEmailUniqueAsync(
                    request.Email, 
                    excludeUserId: request.ExcludeId
                );

                if (isUnique)
                {
                    return Ok(new { isUnique = true });
                }

                var owner = await _emailValidationService.GetEmailOwnerAsync(request.Email);
                return Ok(new 
                { 
                    isUnique = false, 
                    owner = owner 
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // DELETE duplicado removido - usar DeleteUsuario soft delete anterior
    }
}

