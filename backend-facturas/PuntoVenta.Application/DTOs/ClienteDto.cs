using System.ComponentModel.DataAnnotations;
using PuntoVenta.Application.Validators;

namespace PuntoVenta.Application.DTOs
{
    /// <summary>
    /// DTO para crear un Cliente
    /// </summary>
    public class CreateClienteDto
    {
        [Required(ErrorMessage = "El nombre es requerido")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres")]
        [Nombre]
        public string? Nombre { get; set; }

        [Required(ErrorMessage = "El apellido es requerido")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "El apellido debe tener entre 2 y 100 caracteres")]
        [Nombre]
        public string? Apellido { get; set; }

        [Required(ErrorMessage = "La cédula es requerida")]
        [CedulaEcuatoriana]
        public string? Documento { get; set; }

        [StringLength(300, ErrorMessage = "La dirección no puede exceder 300 caracteres")]
        public string? Direccion { get; set; }

        [Phone(ErrorMessage = "El formato del teléfono no es válido")]
        [StringLength(20, ErrorMessage = "El teléfono no puede exceder 20 caracteres")]
        public string? Telefono { get; set; }

        [EmailAddress(ErrorMessage = "El formato del correo no es válido")]
        [StringLength(150, ErrorMessage = "El correo no puede exceder 150 caracteres")]
        public string? Email { get; set; }
    }

    /// <summary>
    /// DTO para actualizar un Cliente
    /// </summary>
    public class UpdateClienteDto
    {
        public int Id { get; set; }

        [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres")]
        [Nombre]
        public string? Nombre { get; set; }

        [StringLength(100, MinimumLength = 2, ErrorMessage = "El apellido debe tener entre 2 y 100 caracteres")]
        [Nombre]
        public string? Apellido { get; set; }

        [StringLength(300, ErrorMessage = "La dirección no puede exceder 300 caracteres")]
        public string? Direccion { get; set; }

        [Phone(ErrorMessage = "El formato del teléfono no es válido")]
        [StringLength(20, ErrorMessage = "El teléfono no puede exceder 20 caracteres")]
        public string? Telefono { get; set; }

        [EmailAddress(ErrorMessage = "El formato del correo no es válido")]
        [StringLength(150, ErrorMessage = "El correo no puede exceder 150 caracteres")]
        public string? Email { get; set; }

        public bool? Activo { get; set; }
    }

    /// <summary>
    /// DTO para que el propio cliente actualice sus datos personales (sin rol admin)
    /// </summary>
    public class UpdateMiPerfilDto
    {
        [StringLength(100, MinimumLength = 2)]
        public string? Nombre { get; set; }

        [StringLength(100, MinimumLength = 2)]
        public string? Apellido { get; set; }

        [StringLength(20)]
        public string? Telefono { get; set; }

        [StringLength(300)]
        public string? Direccion { get; set; }
    }

    /// <summary>
    /// DTO para respuesta de Cliente
    /// </summary>
    public class ClienteResponseDto
    {
        public int Id { get; set; }
        public string? Nombre { get; set; }
        public string? Apellido { get; set; }
        public string? Documento { get; set; }
        public string? Direccion { get; set; }
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public decimal Saldo { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaEliminacion { get; set; }
    }

    /// <summary>
    /// DTO para agregar saldo al cliente
    /// </summary>
    public class AgregarSaldoDto
    {
        [Range(1, 10000, ErrorMessage = "El monto debe estar entre 1 y 10000")]
        public decimal Monto { get; set; }
    }
}
