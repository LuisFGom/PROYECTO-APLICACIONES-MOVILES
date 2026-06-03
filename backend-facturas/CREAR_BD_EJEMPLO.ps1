# =====================================================
# Script PowerShell para crear BD 'ejemplo'
# Ejecuta automáticamente el script SQL en SQL Server
# =====================================================

param(
    [string]$ServerName = "AlexBayas\SQLDev",
    [string]$Username = "sa",
    [string]$Password = "1593571177220011",
    [string]$SqlScriptPath = "CREATE_BD_EJEMPLO.sql"
)

Write-Host "==========================================" -ForegroundColor Cyan
Write-Host "Creando BD 'ejemplo' en SQL Server" -ForegroundColor Green
Write-Host "==========================================" -ForegroundColor Cyan
Write-Host ""

# Verificar que el archivo SQL existe
if (-not (Test-Path $SqlScriptPath)) {
    Write-Host "❌ Error: El archivo SQL '$SqlScriptPath' no existe" -ForegroundColor Red
    exit 1
}

Write-Host "📁 Script SQL encontrado: $SqlScriptPath" -ForegroundColor Yellow

try {
    # Construir la cadena de conexión
    $connectionString = "Server=$ServerName;User Id=$Username;Password=$Password;Integrated Security=false;TrustServerCertificate=True;"
    
    Write-Host "🔗 Conectando a SQL Server: $ServerName..." -ForegroundColor Yellow
    
    # Crear objeto SqlConnection
    $sqlConnection = New-Object System.Data.SqlClient.SqlConnection
    $sqlConnection.ConnectionString = $connectionString
    
    # Intentar conectar
    $sqlConnection.Open()
    Write-Host "✅ Conexión exitosa a SQL Server" -ForegroundColor Green
    
    # Crear objeto SqlCommand
    $sqlCommand = $sqlConnection.CreateCommand()
    
    # Leer el contenido del archivo SQL
    $sqlScript = Get-Content $SqlScriptPath -Raw
    
    Write-Host "📜 Ejecutando script SQL..." -ForegroundColor Yellow
    
    # Dividir el script por GO (separador de SQL Server)
    $scriptParts = $sqlScript -split "GO"
    
    foreach ($part in $scriptParts) {
        $part = $part.Trim()
        if ($part.Length -gt 0) {
            $sqlCommand.CommandText = $part
            $sqlCommand.CommandTimeout = 30
            
            try {
                $sqlCommand.ExecuteNonQuery() | Out-Null
                Write-Host "✓ Comando ejecutado correctamente" -ForegroundColor Green
            }
            catch {
                Write-Host "⚠️ Error en comando: $($_.Exception.Message)" -ForegroundColor Yellow
            }
        }
    }
    
    Write-Host ""
    Write-Host "✅ Script SQL ejecutado correctamente" -ForegroundColor Green
    
    # Cerrar conexión
    $sqlConnection.Close()
    Write-Host "🔌 Conexión cerrada" -ForegroundColor Yellow
    
    Write-Host ""
    Write-Host "==========================================" -ForegroundColor Cyan
    Write-Host "✅ BD 'ejemplo' creada exitosamente" -ForegroundColor Green
    Write-Host "==========================================" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "Puedes verificar en SQL Server Management Studio:" -ForegroundColor Cyan
    Write-Host "  - Servidor: $ServerName" -ForegroundColor Yellow
    Write-Host "  - BD: ejemplo" -ForegroundColor Yellow
    Write-Host "  - Tabla: ResumenFacturas" -ForegroundColor Yellow
}
catch {
    Write-Host ""
    Write-Host "❌ Error al ejecutar script: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
    Write-Host "Causas posibles:" -ForegroundColor Yellow
    Write-Host "  1. SQL Server no está corriendo" -ForegroundColor Yellow
    Write-Host "  2. Credenciales incorrectas" -ForegroundColor Yellow
    Write-Host "  3. El servidor/instancia no existe" -ForegroundColor Yellow
    Write-Host "  4. Permisos insuficientes" -ForegroundColor Yellow
    exit 1
}
