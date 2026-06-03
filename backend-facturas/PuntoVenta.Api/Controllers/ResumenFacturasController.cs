using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PuntoVenta.Application.Interfaces;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PuntoVenta.Api.Controllers
{
    /// <summary>
    /// Controlador para consultar resúmenes de facturas en BD secundaria 'ejemplo'
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ResumenFacturasController : ControllerBase
    {
        private readonly IResumenFacturaService _resumenFacturaService;
        private readonly ILogger<ResumenFacturasController> _logger;

        public ResumenFacturasController(
            IResumenFacturaService resumenFacturaService,
            ILogger<ResumenFacturasController> logger)
        {
            _resumenFacturaService = resumenFacturaService;
            _logger = logger;
        }

        /// <summary>
        /// Obtiene todos los resúmenes de facturas guardados en BD 'ejemplo'
        /// </summary>
        /// <returns>Lista de resúmenes</returns>
        [HttpGet]
        public async Task<IActionResult> GetTodos()
        {
            try
            {
                _logger.LogInformation("[API] Obteniendo todos los resúmenes de facturas");
                var resumenes = await _resumenFacturaService.ObtenerTodosAsync();
                return Ok(new { success = true, data = resumenes });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error al obtener resúmenes: {ex.Message}");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Obtiene resumen de una venta específica por ID de venta
        /// </summary>
        /// <param name="ventaId">ID de la venta</param>
        /// <returns>Resumen de la factura</returns>
        [HttpGet("venta/{ventaId}")]
        public async Task<IActionResult> GetPorVentaId(int ventaId)
        {
            try
            {
                _logger.LogInformation($"[API] Obteniendo resumen para VentaId: {ventaId}");
                var resumen = await _resumenFacturaService.ObtenerPorVentaIdAsync(ventaId);
                
                if (resumen == null)
                    return NotFound(new { success = false, error = $"No se encontró resumen para VentaId: {ventaId}" });
                
                return Ok(new { success = true, data = resumen });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error al obtener resumen: {ex.Message}");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Obtiene resúmenes por rango de fechas
        /// </summary>
        /// <param name="fechaInicio">Fecha de inicio (formato: yyyy-MM-dd)</param>
        /// <param name="fechaFin">Fecha de fin (formato: yyyy-MM-dd)</param>
        /// <returns>Lista de resúmenes en el rango de fechas</returns>
        [HttpGet("rango")]
        public async Task<IActionResult> GetPorFechas(
            [FromQuery] DateTime? fechaInicio,
            [FromQuery] DateTime? fechaFin)
        {
            try
            {
                if (!fechaInicio.HasValue || !fechaFin.HasValue)
                    return BadRequest(new { success = false, error = "Debe proporcionar fechaInicio y fechaFin" });

                _logger.LogInformation($"[API] Obteniendo resúmenes entre {fechaInicio:yyyy-MM-dd} y {fechaFin:yyyy-MM-dd}");
                var resumenes = await _resumenFacturaService.ObtenerPorFechasAsync(fechaInicio.Value, fechaFin.Value);
                
                return Ok(new { success = true, data = resumenes });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error al obtener resúmenes por fechas: {ex.Message}");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Obtiene estadísticas de resúmenes (total ventas, promedio, etc.)
        /// </summary>
        /// <returns>Estadísticas de resúmenes</returns>
        [HttpGet("estadisticas")]
        public async Task<IActionResult> GetEstadisticas()
        {
            try
            {
                _logger.LogInformation("[API] Obteniendo estadísticas de resúmenes");
                var resumenes = await _resumenFacturaService.ObtenerTodosAsync();

                if (resumenes.Count == 0)
                    return Ok(new { success = true, data = new { totalRegistros = 0, ventasTotales = 0, promedio = 0 } });

                var totalVentas = resumenes.Count;
                var sumaTotalVenta = resumenes.Sum(r => r.TotalVenta);
                var sumaSubtotal = resumenes.Sum(r => r.Subtotal);
                var sumaIVA = resumenes.Sum(r => r.TotalIVA);
                var promedio = sumaTotalVenta / totalVentas;

                return Ok(new
                {
                    success = true,
                    data = new
                    {
                        totalRegistros = totalVentas,
                        ventasTotales = sumaTotalVenta,
                        subtotalTotal = sumaSubtotal,
                        ivaTotal = sumaIVA,
                        promedioVenta = promedio,
                        ventaMayor = resumenes.Max(r => r.TotalVenta),
                        ventaMenor = resumenes.Min(r => r.TotalVenta)
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error al obtener estadísticas: {ex.Message}");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }
    }
}
