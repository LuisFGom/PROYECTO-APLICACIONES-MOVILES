-- =====================================================
-- Script para crear la BD 'ejemplo' en SQL Server
-- BD secundaria para guardar resumen de facturas
-- =====================================================

-- Crear base de datos 'ejemplo'
CREATE DATABASE [ejemplo]
GO

-- Usar la base de datos 'ejemplo'
USE [ejemplo]
GO

-- =====================================================
-- Crear tabla ResumenFactura
-- =====================================================
CREATE TABLE [dbo].[ResumenFacturas] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [VentaId] INT NOT NULL,
    [Subtotal] DECIMAL(18, 2) NOT NULL,
    [TotalIVA] DECIMAL(18, 2) NOT NULL,
    [TotalVenta] DECIMAL(18, 2) NOT NULL,
    [UsuarioVenta] NVARCHAR(200) NOT NULL,
    [FechaHora] DATETIME NOT NULL,
    [FechaCreacion] DATETIME DEFAULT GETDATE(),
    [NumeroFactura] NVARCHAR(50) NULL
)
GO

-- Crear índices para optimización
CREATE INDEX [IX_ResumenFacturas_VentaId] ON [dbo].[ResumenFacturas] ([VentaId])
GO

CREATE INDEX [IX_ResumenFacturas_FechaHora] ON [dbo].[ResumenFacturas] ([FechaHora])
GO

-- =====================================================
-- Verificar la creación
-- =====================================================
SELECT 
    'ResumenFacturas' AS [Tabla],
    COUNT(*) AS [Registros]
FROM [dbo].[ResumenFacturas]
GO

-- Ver estructura de la tabla
EXEC sp_help 'ResumenFacturas'
GO
