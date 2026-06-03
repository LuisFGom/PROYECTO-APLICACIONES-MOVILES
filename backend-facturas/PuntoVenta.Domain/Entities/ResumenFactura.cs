namespace PuntoVenta.Domain.Entities
{
    /// <summary>
    /// Entidad que representa el resumen de una factura guardada en BD secundaria
    /// Se sincroniza automáticamente cuando se crea una venta
    /// </summary>
    public class ResumenFactura
    {
        public int Id { get; set; }
        
        /// <summary>
        /// ID de la venta en la BD principal
        /// </summary>
        public int VentaId { get; set; }
        
        /// <summary>
        /// Subtotal de la venta (antes de IVA)
        /// </summary>
        public decimal Subtotal { get; set; }
        
        /// <summary>
        /// Total del IVA
        /// </summary>
        public decimal TotalIVA { get; set; }
        
        /// <summary>
        /// Total de la venta (Subtotal + IVA)
        /// </summary>
        public decimal TotalVenta { get; set; }
        
        /// <summary>
        /// Usuario que realizó la venta
        /// </summary>
        public string UsuarioVenta { get; set; } = string.Empty;
        
        /// <summary>
        /// Fecha y hora en que se realizó la venta
        /// </summary>
        public DateTime FechaHora { get; set; }
        
        /// <summary>
        /// Número de factura (referencia)
        /// </summary>
        public string? NumeroFactura { get; set; }
        
        /// <summary>
        /// Fecha de creación del registro en BD secundaria
        /// </summary>
        public DateTime FechaCreacion { get; set; } = DateTime.Now;
    }
}
