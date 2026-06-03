using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Infrastructure.Persistencia;
using PuntoVenta.Application.Interfaces;
using PuntoVenta.Infrastructure.Repositories;
using PuntoVenta.Infrastructure.Services;

namespace PuntoVenta.Infrastructure
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddInfrastructureServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // Prioridad: ConnectionStrings__DefaultConnection (Azure, Supabase, etc.)
            // Si no existe, usar DATABASE_URL de Railway Postgres.
            var connectionString = configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                connectionString = Environment.GetEnvironmentVariable("DATABASE_URL");

                if (!string.IsNullOrEmpty(connectionString)
                    && (connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
                        || connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)))
                {
                    var uri = new Uri(connectionString);
                    var userInfo = uri.UserInfo.Split(':', 2);
                    var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
                    connectionString =
                        $"Host={uri.Host};Port={uri.Port};Database={uri.AbsolutePath.TrimStart('/')};Username={userInfo[0]};Password={password};SSL Mode=Require;Trust Server Certificate=true";
                }
            }

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "No hay cadena de conexión. Configura ConnectionStrings__DefaultConnection o DATABASE_URL.");
            }
            
            // Register PostgreSQL DbContext
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseNpgsql(connectionString));

            // Register Repositories
            services.AddScoped<IProductRepository, ProductRepository>();
            services.AddScoped<IUsuarioRepository, UsuarioRepository>();
            services.AddScoped<IRolRepository, RolRepository>();
            services.AddScoped<IClienteRepository, ClienteRepository>();
            services.AddScoped<IFacturaRepository, FacturaRepository>();
            services.AddScoped<IErrorLogRepository, ErrorLogRepository>();
            services.AddScoped<IIntentosLoginRepository, IntentosLoginRepository>();
            
            // Register Services
            services.AddScoped<ILoggingService, LoggingService>();
            
            // Register Unit of Work
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            return services;
        }
    }
}

