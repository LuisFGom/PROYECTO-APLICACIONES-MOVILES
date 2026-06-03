using PuntoVenta.Application.Interfaces;
using PuntoVenta.Domain.Entities;
using PuntoVenta.Infrastructure.Persistencia;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PuntoVenta.Infrastructure.Services
{
    /// <summary>
    /// Servicio para sincronizar facturas con la BD secundaria 'ejemplo'
    /// </summary>
    public class ResumenFacturaService : IResumenFacturaService
    {
        private readonly EjemploDbContext _ejemploContext;
        private readonly ILogger<ResumenFacturaService> _logger;

        public ResumenFacturaService(
            EjemploDbContext ejemploContext,
            ILogger<ResumenFacturaService> logger)
        {
            _ejemploContext = ejemploContext;
            _logger = logger;
        }

        /// <summary>
        /// Guarda el resumen de una factura en BD secundaria
        /// Se ejecuta automáticamente después de crear una factura
        /// </summary>
        public async Task<int> GuardarResumenAsync(Factura factura)
        {
            try
            {
                _logger.LogInformation($"📊 Guardando resumen de factura {factura.NumeroFactura} en BD 'ejemplo'...");

                var resumen = new ResumenFactura
                {
                    VentaId = factura.Id,
                    Subtotal = factura.Subtotal,
                    TotalIVA = factura.TotalImpuesto,
                    TotalVenta = factura.TotalVenta,
                    UsuarioVenta = factura.UsuarioNombre,
                    FechaHora = factura.FechaVenta,
                    NumeroFactura = factura.NumeroFactura,
                    FechaCreacion = DateTime.Now
                };

                _ejemploContext.ResumenFacturas.Add(resumen);
                await _ejemploContext.SaveChangesAsync();

                _logger.LogInformation($"✅ Resumen de factura {factura.NumeroFactura} guardado correctamente en BD 'ejemplo'");
                return resumen.Id;
            }
            catch (Exception ex)
            {
                _logger.LogError($"❌ Error al guardar resumen de factura {factura.NumeroFactura} en BD 'ejemplo': {ex.Message}");
                throw new Exception($"Error al sincronizar factura con BD 'ejemplo': {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Obtiene un resumen por ID de venta
        /// </summary>
        public async Task<ResumenFactura?> ObtenerPorVentaIdAsync(int ventaId)
        {
            try
            {
                var resumen = await _ejemploContext.ResumenFacturas
                    .FirstOrDefaultAsync(r => r.VentaId == ventaId);
                
                return resumen;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error al obtener resumen para VentaId {ventaId}: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Obtiene todos los resúmenes
        /// </summary>
        public async Task<List<ResumenFactura>> ObtenerTodosAsync()
        {
            try
            {
                var resumenes = await _ejemploContext.ResumenFacturas
                    .OrderByDescending(r => r.FechaHora)
                    .ToListAsync();
                
                return resumenes;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error al obtener todos los resúmenes: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Obtiene resúmenes por rango de fechas
        /// </summary>
        public async Task<List<ResumenFactura>> ObtenerPorFechasAsync(DateTime fechaInicio, DateTime fechaFin)
        {
            try
            {
                var resumenes = await _ejemploContext.ResumenFacturas
                    .Where(r => r.FechaHora >= fechaInicio && r.FechaHora <= fechaFin)
                    .OrderByDescending(r => r.FechaHora)
                    .ToListAsync();
                
                return resumenes;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error al obtener resúmenes por fechas: {ex.Message}");
                throw;
            }
        }
    }
}
