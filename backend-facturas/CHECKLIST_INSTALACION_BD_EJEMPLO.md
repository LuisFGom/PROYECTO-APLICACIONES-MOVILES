# ✅ CHECKLIST DE INSTALACIÓN - BD Secundaria 'ejemplo'

## Pre-requisitos
- [ ] Visual Studio 2022 o VS Code con C# Extension
- [ ] .NET 8 SDK instalado
- [ ] SQL Server 2019+ instalado en `AlexBayas\SQLDev`
- [ ] PostgreSQL corriendo para BD principal
- [ ] PowerShell 5.1+ (para script de creación)

## Paso 1: Crear la BD Secundaria
- [ ] Abrir PowerShell como Administrador
- [ ] Navegar a: `VersionM\Backend\`
- [ ] Ejecutar: `.\CREAR_BD_EJEMPLO.ps1`
- [ ] Verificar que complete exitosamente
- [ ] (Alternativo) Ejecutar manualmente `CREATE_BD_EJEMPLO.sql` en SQL Server Management Studio

## Paso 2: Verificar Cambios en Código

### Program.cs
- [ ] Verificar que registra `EjemploDbContext`
- [ ] Verificar que registra `IResumenFacturaService`
- [ ] Verificar migraciones de BD `ejemplo` al iniciar

### appsettings.json
- [ ] Verificar `EjemploConnection` está configurado
- [ ] Verificar servidor: `AlexBayas\SQLDev`
- [ ] Verificar contraseña: `1593571177220011`

### CreateVentaCommandHandler.cs
- [ ] Verificar que inyecta `IResumenFacturaService`
- [ ] Verificar que llama `GuardarResumenAsync()` después de crear factura

## Paso 3: Compilación y Migración

### Opción A: Usar dotnet
```bash
cd VersionM\Backend\PuntoVenta.Api
dotnet clean
dotnet build
dotnet ef database update --context EjemploDbContext
dotnet run
```

### Opción B: Usar Visual Studio
- [ ] Abrir solución `PuntoVenta.sln`
- [ ] Compilar (Ctrl + Shift + B)
- [ ] Package Manager Console:
  ```
  Update-Database -Context EjemploDbContext
  ```
- [ ] Run (F5)

## Paso 4: Verificar Funcionamiento

### En SQL Server Management Studio
```sql
-- Conectar a: AlexBayas\SQLDev
-- BD: ejemplo

SELECT * FROM ResumenFacturas
-- Debe estar vacía inicialmente
```

### En la Aplicación
- [ ] Acceder a http://localhost:5000/swagger
- [ ] Autenticarse
- [ ] Ir a "nuevaventa" en el Frontend
- [ ] Crear una factura de prueba
- [ ] Verificar que se crea exitosamente

### En Logs (Consola)
Buscar mensajes como:
```
[STARTUP] Aplicando migraciones de base de datos 'ejemplo'...
[STARTUP] Migraciones de BD 'ejemplo' aplicadas correctamente.

📊 Guardando resumen de factura FAC-001 en BD 'ejemplo'...
✅ Resumen de factura FAC-001 guardado correctamente en BD 'ejemplo'
```

### Verificar en SQL Server
```sql
USE ejemplo
SELECT * FROM ResumenFacturas
-- Debe mostrar 1 registro

SELECT * FROM ResumenFacturas WHERE NumeroFactura = 'FAC-001'
```

## Paso 5: Probar API de Resúmenes

### Endpoint 1: Obtener todos
```bash
curl -X GET "http://localhost:5000/api/resumen-facturas" \
  -H "Authorization: Bearer {token}" \
  -H "Content-Type: application/json"
```

### Endpoint 2: Obtener por venta
```bash
curl -X GET "http://localhost:5000/api/resumen-facturas/venta/1" \
  -H "Authorization: Bearer {token}"
```

### Endpoint 3: Estadísticas
```bash
curl -X GET "http://localhost:5000/api/resumen-facturas/estadisticas" \
  -H "Authorization: Bearer {token}"
```

## Paso 6: Validación Final

### Crear múltiples facturas de prueba
- [ ] Crear 3-5 facturas más
- [ ] Verificar que aparecen en BD `ejemplo`
- [ ] Verificar que los montos son correctos

### Consultar resúmenes
- [ ] Endpoint GET todos funciona
- [ ] Endpoint GET por venta funciona
- [ ] Endpoint GET por rango funciona
- [ ] Endpoint estadísticas funciona

### Verificar logs
- [ ] No hay errores de conexión
- [ ] Se ve "Resumen guardado" para cada factura
- [ ] No hay advertencias relacionadas a BD

## Resolución de Problemas

### Error: "Connection refused"
- [ ] Verificar que SQL Server esté corriendo
- [ ] Verificar nombre del servidor: `AlexBayas\SQLDev`
- [ ] Verificar puerto: 1433 (default)

### Error: "Login failed"
- [ ] Verificar usuario: `sa`
- [ ] Verificar contraseña: `1593571177220011`
- [ ] Verificar que SQL Server Auth está habilitado

### Error: "Database 'ejemplo' does not exist"
- [ ] Ejecutar `CREAR_BD_EJEMPLO.ps1`
- [ ] O ejecutar manualmente `CREATE_BD_EJEMPLO.sql`

### Error: "Timeout expired"
- [ ] Verificar conectividad de red
- [ ] Verificar que SQL Server no está saturado
- [ ] Aumentar timeout en appsettings

### Migraciones no se aplican
- [ ] Ejecutar: `dotnet ef database update --context EjemploDbContext`
- [ ] Verificar que no hay otros `DbContext` activos

## Rollback (si necesario)

Si necesitas revertir los cambios:

### Base de datos
```sql
DROP DATABASE [ejemplo]
```

### Código (git)
```bash
git revert HEAD~N  # N = número de commits a revertir
```

## Performance y Monitoreo

### Queries útiles para monitoreo
```sql
-- Ver resúmenes más recientes
SELECT TOP 10 * FROM ResumenFacturas 
ORDER BY FechaHora DESC

-- Ver estadísticas
SELECT COUNT(*) AS Total, 
       SUM(TotalVenta) AS VentasTotal,
       AVG(TotalVenta) AS PromedioVenta
FROM ResumenFacturas

-- Ver por usuario
SELECT UsuarioVenta, COUNT(*) AS Ventas, SUM(TotalVenta) AS Total
FROM ResumenFacturas
GROUP BY UsuarioVenta
```

### Mantenimiento
- [ ] Crear backup de BD `ejemplo` regularmente
- [ ] Limpiar registros antiguos si es necesario
- [ ] Monitorear tamaño de tabla

## Documentación Complementaria

- Guía detallada: `GUIA_SINCRONIZACION_BD_EJEMPLO.md`
- Resumen técnico: `RESUMEN_CAMBIOS_BD_EJEMPLO.md`
- Script SQL: `CREATE_BD_EJEMPLO.sql`
- Script PowerShell: `CREAR_BD_EJEMPLO.ps1`

## Contacto y Soporte

Si hay problemas:
1. Revisar logs de consola
2. Consultar guías de documentación
3. Verificar scripts SQL en `ejemplo`
4. Revisar conectividad de red

---

**Fecha**: 27 de Abril, 2026
**Versión**: 1.0
**Estado**: Listo para instalar
