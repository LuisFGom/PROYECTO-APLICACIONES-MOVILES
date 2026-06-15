using PuntoVenta.Infrastructure;
using PuntoVenta.Infrastructure.Persistencia;
using PuntoVenta.Infrastructure.Services;
using PuntoVenta.Application.Services;
using PuntoVenta.Application.Interfaces;
using PuntoVenta.Application.Options;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using MediatR;
using PuntoVenta.Api.Extensions;
using Microsoft.OpenApi.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Permitir conexiones desde otros dispositivos de la red local
builder.WebHost.UseUrls("http://0.0.0.0:56398");

// 1. Agregar Servicios de Infraestructura (DB, Identity, Repositorios)
builder.Services.AddInfrastructureServices(builder.Configuration);

// 2. Configurar y registrar SmtpSettings
builder.Services.Configure<SmtpSettings>(builder.Configuration.GetSection(SmtpSettings.SectionKey));

// 3. Registrar servicios de aplicación
builder.Services.AddScoped<IEmailValidationService, EmailValidationService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IResumenFacturaService, ResumenFacturaService>();

// 4. Registrar DbContext para BD secundaria 'ejemplo'
builder.Services.AddDbContext<EjemploDbContext>();
Console.WriteLine("[STARTUP] BD 'ejemplo' registrada para inyección de dependencias.");

// 5. Registrar MediatR - Escanear el ensamblado de Application donde están los handlers
builder.Services.AddMediatR(typeof(PuntoVenta.Application.Features.Usuarios.Commands.CreateUsuarioCommand).Assembly);

// Lectura de la clave secreta desde appsettings.json
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var key = Encoding.ASCII.GetBytes(jwtSettings["SecretKey"] ?? "EstaEsUnaClaveSuperSecretaDeAlMenos32CaracteresParaFirmarJWT");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = false,
        ValidateAudience = false
    };
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", builder =>
    {
        builder
            .AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });
builder.Services.AddEndpointsApiExplorer();

// Registrar el documento Swagger "v1" con autenticación JWT
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "PuntoVenta API",
        Version = "v1",
        Description = "API de ejemplo para PuntoVenta"
    });

    // Configurar autenticación JWT en Swagger
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Ingresa el token JWT en el formato: Bearer {tu token}"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

static void ApplyDatabaseMigrations(IServiceProvider services, IConfiguration configuration)
{
    using var scope = services.CreateScope();

    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    try
    {
        Console.WriteLine("[STARTUP] Aplicando migraciones de base de datos principal...");
        dbContext.Database.Migrate();
        Console.WriteLine("[STARTUP] Migraciones de BD principal aplicadas correctamente.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[STARTUP ERROR] Error al aplicar migraciones: {ex.Message}");
        try
        {
            Console.WriteLine("[STARTUP] Intentando crear base de datos principal...");
            dbContext.Database.EnsureCreated();
            Console.WriteLine("[STARTUP] Base de datos principal creada/verificada.");
        }
        catch (Exception ex2)
        {
            Console.WriteLine($"[STARTUP ERROR] Error al crear base de datos principal: {ex2.Message}");
        }
    }

    var ejemploConnection = configuration.GetConnectionString("EjemploConnection");
    if (!string.IsNullOrWhiteSpace(ejemploConnection))
    {
        try
        {
            var ejemploContext = scope.ServiceProvider.GetRequiredService<EjemploDbContext>();
            Console.WriteLine("[STARTUP] Aplicando migraciones de base de datos 'ejemplo'...");
            ejemploContext.Database.Migrate();
            Console.WriteLine("[STARTUP] Migraciones de BD 'ejemplo' aplicadas correctamente.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[STARTUP WARNING] Error al aplicar migraciones en BD 'ejemplo': {ex.Message}");
        }
    }
    else
    {
        Console.WriteLine("[STARTUP] EjemploConnection vacía — se omite SQL Server (solo PostgreSQL).");
    }
}

// Migraciones en segundo plano: Railway healthcheck no espera 5+ min con BD grande.
app.Lifetime.ApplicationStarted.Register(() =>
{
    _ = Task.Run(() =>
    {
        try
        {
            ApplyDatabaseMigrations(app.Services, app.Configuration);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[STARTUP ERROR] Migraciones en background: {ex}");
        }
    });
});

// Healthcheck ligero (Railway + probes)
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

// Habilitar Swagger en todos los entornos (para producción también)
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.RoutePrefix = "swagger";
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "PuntoVenta API v1");
});

// En desarrollo, no redirigir HTTP a HTTPS para evitar problemas con CORS preflight
if (!app.Environment.IsDevelopment())
{
    // Deshabilitado para Railway ya que maneja HTTPS a nivel de proxy
    // app.UseHttpsRedirection();
}

app.UseExceptionHandlingMiddleware();

// Middleware para loguear roles
app.UseMiddleware<PuntoVenta.Api.Middleware.RoleLoggingMiddleware>();

app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapGet("/", () => Results.Redirect("/swagger/index.html"));

app.Run();
