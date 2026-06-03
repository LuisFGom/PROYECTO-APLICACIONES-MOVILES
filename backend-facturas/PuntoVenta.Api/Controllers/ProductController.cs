using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Application.DTOs;
using PuntoVenta.Application.Features.Products.Commands.CreateProduct;
using PuntoVenta.Application.Features.Products.Commands.UpdateProduct;
using PuntoVenta.Application.Features.Products.Commands.DeleteProduct;
using PuntoVenta.Application.Features.Products.Queries.GetProducts;
using PuntoVenta.Application.Features.Auditorias.Commands;
using PuntoVenta.Application.Interfaces;
using PuntoVenta.Domain.Entities;
using System;
using System.Security.Claims;

namespace PuntoVenta.Api.Controllers
{
    public class ActualizarImagenDto
    {
        public string? ImagenUrl { get; set; }
    }

    [Authorize]
    [Route("api/productos")]
    [ApiController]
    public class ProductosController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly IUnitOfWork _unitOfWork;

        public ProductosController(IMediator mediator, IUnitOfWork unitOfWork)
        {
            _mediator = mediator;
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public async Task<IActionResult> GetProductos([FromQuery] int page = 1, [FromQuery] int limit = 30, [FromQuery] string? search = null)
        {
            if (page < 1) page = 1;
            if (limit < 1) limit = 30;
            if (limit > 10000) limit = 10000;
            var skip = (page - 1) * limit;

            var query = _unitOfWork.Productos
                .AsQueryable()
                .Where(p => p.Activo);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var searchLower = search.Trim().ToLower();
                query = query.Where(p =>
                    EF.Functions.ILike(p.Nombre, $"{searchLower}%") ||
                    EF.Functions.ILike(p.Descripcion ?? "", $"%{searchLower}%") ||
                    EF.Functions.ILike(p.Codigo ?? "", $"%{searchLower}%"));
            }

            var total = await query.CountAsync();
            var productosPagina = await query
                .OrderBy(p => p.Nombre)
                .Skip(skip)
                .Take(limit)
                .ToListAsync();

            return Ok(new PagedResponseDto<Product>
            {
                Total = total,
                Page = page,
                Limit = limit,
                Data = productosPagina
            });
        }

        [Authorize(Roles = "Administrador,Admin")]
        [HttpPost]
        public async Task<IActionResult> CrearProducto([FromBody] CreateProductCommand command)
        {
            try
            {
                // Agregar información del usuario
                command.UsuarioId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "desconocido";
                var nombre = User.FindFirst(ClaimTypes.Name)?.Value ?? "";
                var apellido = User.FindFirst(ClaimTypes.Surname)?.Value ?? "";
                command.NombreUsuario = $"{nombre} {apellido}".Trim();

                var id = await _mediator.Send(command);
                return CreatedAtAction(nameof(GetProductos), new { id }, new { Message = $"Producto creado con ID: {id}" });
            }
            catch (Exception ex)
            {
                // Verificar si es error de código duplicado
                if (ex.Message.Contains("Ya existe un producto con este código") || 
                    ex.Message.Contains("código"))
                {
                    return Conflict(new { message = "Ya existe un producto con este código de barras" });
                }
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize(Roles = "Administrador,Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> ActualizarProducto(int id, [FromBody] UpdateProductCommand command)
        {
            if (id != command.Id) return BadRequest();

            // Agregar información del usuario
            command.UsuarioId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "desconocido";
            var nombre = User.FindFirst(ClaimTypes.Name)?.Value ?? "";
            var apellido = User.FindFirst(ClaimTypes.Surname)?.Value ?? "";
            command.NombreUsuario = $"{nombre} {apellido}".Trim();
            
            await _mediator.Send(command);
            return NoContent();
        }

        [Authorize(Roles = "Administrador,Admin")]
        [HttpPatch("{id}/imagen")]
        public async Task<IActionResult> ActualizarImagenProducto(int id, [FromBody] ActualizarImagenDto dto)
        {
            var producto = await _unitOfWork.Productos.GetByIdAsync(id);
            if (producto == null) return NotFound(new { mensaje = "Producto no encontrado" });
            producto.ImagenUrl = dto.ImagenUrl;
            producto.FechaActualizacion = DateTime.UtcNow;
            await _unitOfWork.Productos.UpdateAsync(producto);
            await _unitOfWork.SaveChangesAsync();
            return Ok(new { imagenUrl = producto.ImagenUrl });
        }

        [Authorize(Roles = "Administrador,Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> EliminarProducto(int id, [FromQuery] string? motivo = null)
        {
            try
            {
                // Obtener el producto antes de eliminarlo
                var producto = await _unitOfWork.Productos.GetByIdAsync(id);
                if (producto == null)
                {
                    return NotFound(new { mensaje = "Producto no encontrado" });
                }

                // Obtener información del administrador
                var adminId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
                var adminIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "desconocido";
                var nombre = User.FindFirst(ClaimTypes.Name)?.Value ?? "";
                var apellido = User.FindFirst(ClaimTypes.Surname)?.Value ?? "";
                var adminNombre = $"{nombre} {apellido}".Trim();
                if (string.IsNullOrWhiteSpace(adminNombre)) adminNombre = "Sistema";

                // Registrar la eliminación
                var eliminacion = new EliminacionProducto
                {
                    ProductoEliminadoId = producto.Id,
                    CodigoProductoEliminado = producto.Codigo,
                    NombreProductoEliminado = producto.Nombre,
                    DescripcionProductoEliminado = producto.Descripcion,
                    PrecioVentaProductoEliminado = producto.Precio,
                    PrecioCostoProductoEliminado = producto.PrecioCompra,
                    StockProductoEliminado = producto.Stock,
                    AdministradorId = adminId,
                    NombreAdministrador = adminNombre,
                    FechaEliminacion = DateTime.UtcNow,
                    MotivoEliminacion = motivo,
                    TipoEliminacion = "Desactivación",
                    IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                };

                await _unitOfWork.EliminacionesProductos.AddAsync(eliminacion);

                // Desactivar el producto
                producto.Activo = false;
                producto.FechaActualizacion = DateTime.UtcNow;
                await _unitOfWork.Productos.UpdateAsync(producto);

                await _unitOfWork.SaveChangesAsync();

                // Registrar auditoría
                try
                {
                    await _mediator.Send(new RegistrarAuditoriaAccionCommand
                    {
                        UsuarioId = adminIdStr,
                        NombreUsuario = adminNombre,
                        TipoAccion = "Eliminar",
                        Modulo = "Productos",
                        Descripcion = $"Producto '{producto.Nombre}' eliminado (desactivado). Motivo: {(motivo ?? "No especificado")}",
                        RegistroAfectadoId = producto.Id,
                        RegistroAfectadoDescripcion = $"Producto: {producto.Nombre} (Código: {producto.Codigo})",
                        DireccionIP = HttpContext.Connection.RemoteIpAddress?.ToString()
                    });
                }
                catch (Exception auditEx)
                {
                    // Log pero no fallar
                    System.Console.WriteLine($"Advertencia: No se pudo registrar auditoría: {auditEx.Message}");
                }

                return Ok(new { mensaje = "Producto eliminado correctamente" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }
    }
}
