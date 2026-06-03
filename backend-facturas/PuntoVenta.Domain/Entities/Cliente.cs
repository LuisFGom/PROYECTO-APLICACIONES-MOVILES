namespace PuntoVenta.Domain.Entities
{
    /// <summary>
    /// Client entity for PostgreSQL
    /// </summary>
    public class Cliente
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public string Documento { get; set; } = string.Empty;
        public string Direccion { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool Activo { get; set; } = true;
        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
        public DateTime? FechaEliminacion { get; set; }
        public decimal Saldo { get; set; } = 0;
        public int? UserId { get; set; }
    }
}
