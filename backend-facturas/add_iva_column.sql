-- Script para agregar la columna PorcentajeIVA a la tabla productos
-- Ejecutar este script en PostgreSQL

-- Verificar si la columna ya existe
DO $$
BEGIN
  IF NOT EXISTS (
    SELECT 1 FROM information_schema.columns 
    WHERE table_name = 'productos' AND column_name = 'porcentaje_iva'
  ) THEN
    ALTER TABLE productos ADD COLUMN porcentaje_iva decimal(5,2) NOT NULL DEFAULT 0;
    RAISE NOTICE 'Columna porcentaje_iva agregada exitosamente a la tabla productos';
  ELSE
    RAISE NOTICE 'La columna porcentaje_iva ya existe en la tabla productos';
  END IF;
END $$;
