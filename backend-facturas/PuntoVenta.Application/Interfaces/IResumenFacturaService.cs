using PuntoVenta.Domain.Entities;
using System.Threading.Tasks;

namespace PuntoVenta.Application.Interfaces
{
    /// <summary>
    /// Interfaz para el servicio de sincronización con BD secundaria
    /// </summary>
    public interface IResumenFacturaService
    {
        /// <summary>
        /// Guarda el resumen de una factura en la BD secundaria 'ejemplo'
        /// </summary>
        /// <param name="factura">Factura a sincronizar</param>
        /// <returns>ID del resumen guardado</returns>
        Task<int> GuardarResumenAsync(Factura factura);

        /// <summary>
        /// Obtiene un resumen por ID de venta
        /// </summary>
        Task<ResumenFactura?> ObtenerPorVentaIdAsync(int ventaId);

        /// <summary>
        /// Obtiene todos los resúmenes
        /// </summary>
        Task<List<ResumenFactura>> ObtenerTodosAsync();

        /// <summary>
        /// Obtiene resúmenes por rango de fechas
        /// </summary>
        Task<List<ResumenFactura>> ObtenerPorFechasAsync(DateTime fechaInicio, DateTime fechaFin);
    }
}
