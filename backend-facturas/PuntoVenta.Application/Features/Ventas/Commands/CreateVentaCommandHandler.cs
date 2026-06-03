using MediatR;
using PuntoVenta.Application.Interfaces;
using PuntoVenta.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace PuntoVenta.Application.Features.Ventas.Commands
{
    public class CreateVentaCommandHandler : IRequestHandler<CreateVentaCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmailService _emailService;
        private readonly IResumenFacturaService _resumenFacturaService;
        private readonly ILogger<CreateVentaCommandHandler> _logger;

        public CreateVentaCommandHandler(
            IUnitOfWork unitOfWork, 
            IEmailService emailService,
            IResumenFacturaService resumenFacturaService,
            ILogger<CreateVentaCommandHandler> logger)
        {
            _unitOfWork = unitOfWork;
            _emailService = emailService;
            _resumenFacturaService = resumenFacturaService;
            _logger = logger;
        }

        public async Task<int> Handle(CreateVentaCommand request, CancellationToken cancellationToken)
        {
            // Validar que hay detalles
            if (request.Detalles == null || !request.Detalles.Any())
            {
                throw new Exception("La factura debe tener al menos un producto");
            }

            // Validar que los productos existen y tienen stock
            decimal subtotal = 0;
            var detallesVenta = new List<DetalleVenta>();

            // Get cliente info if provided
            string clienteNombre = string.Empty;
            string clienteDocumento = string.Empty;
            if (request.ClienteId.HasValue)
            {
                var cliente = await _unitOfWork.Clientes.GetByIdAsync(request.ClienteId.Value);
                if (cliente != null)
                {
                    clienteNombre = cliente.Nombre;
                    clienteDocumento = cliente.Documento;
                }
            }

            // Get usuario info
            string usuarioNombre = string.Empty;
            var usuario = await _unitOfWork.Usuarios.GetByIdAsync(request.UsuarioId);
            if (usuario != null)
            {
                usuarioNombre = usuario.Nombre;
            }

            foreach (var detalle in request.Detalles)
            {
                var producto = await _unitOfWork.Productos.GetByIdAsync(detalle.ProductoId);
                if (producto == null)
                {
                    throw new Exception($"El producto con ID {detalle.ProductoId} no existe");
                }

                if (producto.Stock < detalle.Cantidad)
                {
                    throw new Exception($"Stock insuficiente para {producto.Nombre}. Disponible: {producto.Stock}, Solicitado: {detalle.Cantidad}");
                }

                // Calcular total del detalle
                decimal totalDetalle = (detalle.PrecioUnitario * detalle.Cantidad) - detalle.Descuento;
                subtotal += totalDetalle;

                // Crear detalle de venta
                var detalleVenta = new DetalleVenta
                {
                    ProductoId = producto.Id,
                    ProductoNombre = producto.Nombre,
                    CodigoBarra = producto.Codigo,
                    Cantidad = detalle.Cantidad,
                    PrecioUnitario = detalle.PrecioUnitario,
                    Descuento = detalle.Descuento,
                    Total = totalDetalle
                };

                detallesVenta.Add(detalleVenta);
            }

            // Crear la factura
            var factura = new Factura
            {
                NumeroFactura = await _unitOfWork.Facturas.GenerarNumeroFacturaAsync(),
                FechaVenta = DateTime.UtcNow,
                UsuarioId = request.UsuarioId,
                UsuarioNombre = usuarioNombre,
                ClienteId = request.ClienteId,
                ClienteNombre = clienteNombre,
                ClienteDocumento = clienteDocumento,
                Subtotal = subtotal,
                PorcentajeIVA = 12m,
                TotalImpuesto = subtotal * 0.12m,
                TotalVenta = subtotal + (subtotal * 0.12m),
                Estado = "Completada",
                Observaciones = request.Observaciones ?? string.Empty,
                Detalles = detallesVenta
            };

            try
            {
                // Guardar factura
                var facturaId = await _unitOfWork.Facturas.AddAsync(factura);

                // Descontar stock de productos
                foreach (var detalle in detallesVenta)
                {
                    await _unitOfWork.Productos.UpdateStockAsync(detalle.ProductoId, -detalle.Cantidad);
                }

                // Descontar saldo del cliente
                if (request.ClienteId.HasValue)
                {
                    var clienteParaDescontar = await _unitOfWork.Clientes.GetByIdAsync(request.ClienteId.Value);
                    if (clienteParaDescontar != null)
                    {
                        clienteParaDescontar.Saldo -= factura.TotalVenta;
                        await _unitOfWork.Clientes.UpdateAsync(clienteParaDescontar);
                    }
                }

                await _unitOfWork.SaveChangesAsync();

                // 📊 SINCRONIZAR RESUMEN EN BD SECUNDARIA 'ejemplo'
                try
                {
                    await _resumenFacturaService.GuardarResumenAsync(factura);
                    _logger.LogInformation($"📊 Resumen de factura sincronizado en BD 'ejemplo' - Factura: {factura.NumeroFactura}");
                }
                catch (Exception syncEx)
                {
                    _logger.LogWarning($"⚠️ No se pudo sincronizar resumen en BD 'ejemplo': {syncEx.Message}");
                    // No lanzar excepción, solo advertencia - la venta se crea de todas formas
                }

                // Enviar email de confirmación de venta si el cliente tiene email
                if (!string.IsNullOrWhiteSpace(factura.ClienteNombre) && factura.ClienteId.HasValue)
                {
                    var cliente = await _unitOfWork.Clientes.GetByIdAsync(factura.ClienteId.Value);
                    if (cliente != null && !string.IsNullOrWhiteSpace(cliente.Email))
                    {
                        try
                        {
                            await _emailService.SendVentaCreatedEmailAsync(
                                cliente.Email,
                                cliente.Nombre,
                                factura.NumeroFactura,
                                factura.TotalVenta,
                                factura.UsuarioNombre
                            );
                            _logger.LogInformation($"✅ Email de venta enviado a {cliente.Email} - Factura: {factura.NumeroFactura}");
                        }
                        catch (Exception emailEx)
                        {
                            _logger.LogWarning($"⚠️ No se pudo enviar email de venta a {cliente.Email}: {emailEx.Message}");
                        }
                    }
                }

                return facturaId;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al crear la factura: {ex.Message}");
            }
        }
    }
}
