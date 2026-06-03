-- Insertar Productos de Prueba
INSERT INTO productos (nombre, codigo, descripcion, precio, precio_compra, stock, stock_minimo, activo, fecha_creacion)
VALUES
  ('Laptop Dell', 'DELL-001', 'Laptop Dell XPS 13 Pulgadas', 1200.00, 800.00, 5, 2, true, NOW()),
  ('Mouse Logitech', 'LOG-002', 'Mouse inalámbrico Logitech MX Master', 99.99, 50.00, 20, 5, true, NOW()),
  ('Teclado Mecánico', 'KEY-003', 'Teclado mecánico RGB', 150.00, 80.00, 15, 3, true, NOW()),
  ('Monitor LG 27"', 'LG-004', 'Monitor LG 27 pulgadas 4K', 450.00, 250.00, 8, 1, true, NOW()),
  ('Cable HDMI', 'HDM-005', 'Cable HDMI 2.1 de 3 metros', 25.00, 10.00, 100, 20, true, NOW()),
  ('Hub USB-C', 'HUB-006', 'Hub USB-C con 7 puertos', 79.99, 40.00, 12, 3, true, NOW()),
  ('Webcam HD', 'WEB-007', 'Webcam Full HD 1080p', 89.99, 45.00, 18, 4, true, NOW()),
  ('Headset Gamer', 'HEAD-008', 'Headset gamer con micrófono', 120.00, 70.00, 25, 5, true, NOW()),
  ('SSD 1TB', 'SSD-009', 'Disco SSD 1TB velocidad 3.5GB/s', 110.00, 65.00, 30, 10, true, NOW()),
  ('Adaptador DP', 'ADP-010', 'Adaptador DisplayPort a HDMI', 35.00, 15.00, 40, 8, true, NOW());
