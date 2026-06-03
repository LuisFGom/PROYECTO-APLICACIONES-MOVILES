using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using PuntoVenta.Domain.Entities;

namespace PuntoVenta.Infrastructure.Persistencia
{
    /// <summary>
    /// DbContext para la BD secundaria 'ejemplo'
    /// Almacena resumen de facturas sincronizadas desde la BD principal
    /// </summary>
    public class EjemploDbContext : DbContext
    {
        private readonly IConfiguration _configuration;

        public EjemploDbContext(DbContextOptions<EjemploDbContext> options, IConfiguration configuration)
            : base(options)
        {
            _configuration = configuration;
        }

        public DbSet<ResumenFactura> ResumenFacturas { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            base.OnConfiguring(optionsBuilder);
            
            // Configurar SQL Server si no está ya configurado
            if (!optionsBuilder.IsConfigured)
            {
                var connectionString = _configuration.GetConnectionString("EjemploConnection");
                if (!string.IsNullOrEmpty(connectionString))
                {
                    optionsBuilder.UseSqlServer(connectionString);
                }
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configuración de ResumenFactura
            modelBuilder.Entity<ResumenFactura>(entity =>
            {
                entity.ToTable("ResumenFacturas");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();
                entity.Property(e => e.VentaId).IsRequired();
                entity.Property(e => e.Subtotal).HasColumnType("decimal(18,2)").IsRequired();
                entity.Property(e => e.TotalIVA).HasColumnType("decimal(18,2)").IsRequired();
                entity.Property(e => e.TotalVenta).HasColumnType("decimal(18,2)").IsRequired();
                entity.Property(e => e.UsuarioVenta).HasMaxLength(200).IsRequired();
                entity.Property(e => e.FechaHora).IsRequired();
                entity.Property(e => e.NumeroFactura).HasMaxLength(50);
                entity.Property(e => e.FechaCreacion).HasDefaultValueSql("GETDATE()");

                // Índices para búsquedas rápidas
                entity.HasIndex(e => e.VentaId).IsUnique();
                entity.HasIndex(e => e.FechaHora);
                entity.HasIndex(e => e.NumeroFactura);
            });
        }
    }
}

