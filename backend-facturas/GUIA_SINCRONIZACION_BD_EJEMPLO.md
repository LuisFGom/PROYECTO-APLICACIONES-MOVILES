# Implementación de Sincronización con BD Secundaria 'ejemplo'

## Descripción General
Se ha implementado un sistema de sincronización automática que guarda un resumen de cada factura en una Base de Datos secundaria llamada `ejemplo` en el servidor SQL Server `AlexBayas\SQLDev`.

## Datos que se sincronizan

Cuando se guarda una factura, automáticamente se crea un registro en la tabla `ResumenFacturas` con:
- **ID de venta** (VentaId)
- **Subtotal** de la venta
- **Total del IVA** (TotalIVA)
- **Total de la venta** (TotalVenta)
- **Usuario que hizo la venta** (UsuarioVenta)
- **Fecha y hora de la venta** (FechaHora)
- **Número de factura** (NumeroFactura) - opcional
- **Fecha de creación** del registro en BD

## Estructura de la solución

### 1. BD Secundaria (SQL Server)
- **Servidor**: `AlexBayas\SQLDev`
- **Base de datos**: `ejemplo`
- **Tabla**: `ResumenFacturas`
- **Contraseña SA**: `1593571177220011`

### 2. Archivos creados en Backend

```
PuntoVenta.Domain/
├── Entities/
│   └── ResumenFactura.cs          (Entidad para el resumen)

PuntoVenta.Application/
├── Interfaces/
│   └── IResumenFacturaService.cs  (Interfaz del servicio)
└── Services/
    └── ResumenFacturaService.cs   (Implementación del servicio)

PuntoVenta.Infrastructure/
├── Persistencia/
│   └── EjemploDbContext.cs        (DbContext para BD 'ejemplo')
└── Migraciones/
    └── 20260427_CreateEjemploDbInitial.cs (Migración inicial)

PuntoVenta.Api/
├── Controllers/
│   └── ResumenFacturasController.cs (API para consultar resúmenes)
└── appsettings.json               (Configuración actualizada)
```

## Pasos de instalación

### Paso 1: Crear la BD 'ejemplo' en SQL Server

Ejecuta el script SQL incluido:
```
Backend/CREATE_BD_EJEMPLO.sql
```

Este script:
- Crea la BD `ejemplo`
- Crea la tabla `ResumenFacturas` con la estructura necesaria
- Crea índices para optimización

### Paso 2: Verificar la configuración en appsettings.json

En `PuntoVenta.Api/appsettings.json`, ya está configurada la cadena de conexión:

```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Port=5432;Database=PuntoVentaDbVersionM;Username=postgres;Password=1593571177220011",
  "EjemploConnection": "Server=AlexBayas\\SQLDev;Database=ejemplo;User Id=sa;Password=1593571177220011;TrustServerCertificate=True;"
}
```

### Paso 3: Ejecutar la aplicación

Al iniciar la aplicación:
1. Se aplicarán las migraciones automáticamente a ambas BDs
2. Se verificará la conexión a la BD `ejemplo`
3. Los logs mostrarán el estado de las migraciones

### Paso 4: Probar la funcionalidad

#### Al crear una factura:
1. La factura se guarda en la BD principal (PostgreSQL)
2. Automáticamente se crea un registro en `BD ejemplo > tabla ResumenFacturas`
3. Si hay error en la sincronización, la venta se crea de todas formas (error no crítico)

#### Consultar resúmenes guardados:

**Obtener todos los resúmenes:**
```
GET /api/resumen-facturas
Authorization: Bearer {token}
```

**Obtener resumen de una venta específica:**
```
GET /api/resumen-facturas/venta/{ventaId}
Authorization: Bearer {token}
```

**Obtener resúmenes por rango de fechas:**
```
GET /api/resumen-facturas/rango?fechaInicio=2024-01-01&fechaFin=2024-12-31
Authorization: Bearer {token}
```

**Obtener estadísticas:**
```
GET /api/resumen-facturas/estadisticas
Authorization: Bearer {token}
```

Respuesta ejemplo:
```json
{
  "success": true,
  "data": {
    "totalRegistros": 150,
    "ventasTotales": 45000.00,
    "subtotalTotal": 40000.00,
    "ivaTotal": 5000.00,
    "promedioVenta": 300.00,
    "ventaMayor": 2500.00,
    "ventaMenor": 50.00
  }
}
```

## Archivos modificados

### 1. `PuntoVenta.Api/Program.cs`
- Registra `EjemploDbContext`
- Registra `IResumenFacturaService`
- Aplica migraciones de ambas BDs al iniciar

### 2. `PuntoVenta.Application/Features/Ventas/Commands/CreateVentaCommandHandler.cs`
- Llama a `IResumenFacturaService.GuardarResumenAsync()` después de crear la factura
- Incluye logging de la sincronización

### 3. `PuntoVenta.Api/appsettings.json`
- Agrega la cadena de conexión `EjemploConnection` para BD secundaria

## Monitoreo

### Logs
En la consola de ejecución verás mensajes como:

```
[STARTUP] Aplicando migraciones de base de datos 'ejemplo'...
[STARTUP] Migraciones de BD 'ejemplo' aplicadas correctamente.

📊 Guardando resumen de factura FAC-001 en BD 'ejemplo'...
✅ Resumen de factura FAC-001 guardado correctamente en BD 'ejemplo'
```

### Errores
Si hay problemas de conexión:
```
[STARTUP WARNING] Error al aplicar migraciones en BD 'ejemplo': ...
```

En este caso, verifica:
1. La cadena de conexión en appsettings.json
2. Que SQL Server esté ejecutándose
3. Que la BD `ejemplo` exista
4. Permisos de usuario SA

## Consultas SQL útiles

### Ver todos los resúmenes guardados
```sql
USE ejemplo
SELECT * FROM ResumenFacturas
ORDER BY FechaHora DESC
```

### Ver totales por usuario
```sql
SELECT 
    UsuarioVenta,
    COUNT(*) AS 'Num Ventas',
    SUM(TotalVenta) AS 'Total Vendido',
    AVG(TotalVenta) AS 'Promedio'
FROM ResumenFacturas
GROUP BY UsuarioVenta
```

### Ver resúmenes por fecha
```sql
SELECT * FROM ResumenFacturas
WHERE CAST(FechaHora AS DATE) = '2024-01-15'
ORDER BY FechaHora DESC
```

### Ver resúmenes sin sincronizar (si hay problema de conexión)
```sql
-- Esta consulta muestra cuáles BDs no están sincronizadas
-- En BD principal: Ventas sin resumen en BD secundaria
SELECT v.* FROM facturas v
WHERE v.id NOT IN (SELECT VentaId FROM [AlexBayas\SQLDev].ejemplo.dbo.ResumenFacturas)
```

## Seguridad

- La contraseña está en `appsettings.json` (en producción, usar variables de entorno)
- Los endpoints están protegidos con `[Authorize]`
- Solo usuarios autenticados pueden consultar resúmenes

## Próximas mejoras

1. Agregar endpoint para resincronizar facturas antiguas
2. Agregar auditoría de cambios en BD secundaria
3. Crear reportes por período
4. Exportar a Excel/PDF desde BD secundaria
5. Agregar alertas de inconsistencias

---

**Fecha de implementación**: 27 de Abril, 2026
**Versión**: 1.0
