-- Insertar Productos de Prueba en la tabla productos
INSERT INTO productos ("Nombre", "Codigo", "Descripcion", "Precio", "PrecioCompra", "Stock", "StockMinimo", "PorcentajeIVA", "Activo", "FechaCreacion", "FechaActualizacion")
VALUES
  ('Laptop Dell', 'DELL-001', 'Laptop Dell XPS 13 Pulgadas', 1200.00, 800.00, 5, 2, 12.00, true, NOW(), NOW()),
  ('Mouse Logitech', 'LOG-002', 'Mouse inalámbrico Logitech MX Master', 99.99, 50.00, 20, 5, 12.00, true, NOW(), NOW()),
  ('Teclado Mecánico', 'KEY-003', 'Teclado mecánico RGB', 150.00, 80.00, 15, 3, 12.00, true, NOW(), NOW()),
  ('Monitor LG 27"', 'LG-004', 'Monitor LG 27 pulgadas 4K', 450.00, 250.00, 8, 1, 12.00, true, NOW(), NOW()),
  ('Cable HDMI', 'HDM-005', 'Cable HDMI 2.1 de 3 metros', 25.00, 10.00, 100, 20, 12.00, true, NOW(), NOW()),
  ('Hub USB-C', 'HUB-006', 'Hub USB-C con 7 puertos', 79.99, 40.00, 12, 3, 12.00, true, NOW(), NOW()),
  ('Webcam HD', 'WEB-007', 'Webcam Full HD 1080p', 89.99, 45.00, 18, 4, 12.00, true, NOW(), NOW()),
  ('Headset Gamer', 'HEAD-008', 'Headset gamer con micrófono', 120.00, 70.00, 25, 5, 12.00, true, NOW(), NOW()),
  ('SSD 1TB', 'SSD-009', 'Disco SSD 1TB velocidad 3.5GB/s', 110.00, 65.00, 30, 10, 12.00, true, NOW(), NOW()),
  ('Adaptador DP', 'ADP-010', 'Adaptador DisplayPort a HDMI', 35.00, 15.00, 40, 8, 12.00, true, NOW(), NOW());
