-- Costo franquicia automatico (2026-12-14/18). Pedido de Nicolas: que no se graben costos FR en 0.
-- Reemplaza el UPDATE que se corria a mano todos los dias.
--
-- Que hace:
--  1) Al grabar o modificar un movimiento (Ventas, Stock, Traslados, Ofertas, APicada, Hacienda_Salidas),
--     si el costo FR quedo en 0 o NULL y hay precio en Precios_Franquicia, lo completa (dbo.f_Precio_fr).
--     Sirve para todo lo que graba: web/API, Programa1, SPs y cargas a mano.
--  2) Al cargar o cambiar un precio en Precios_Franquicia, completa los movimientos de esa sucursal y producto
--     con fecha >= a la del precio que todavia tengan costo FR en 0 o NULL.
--  Nunca pisa un costo FR distinto de 0 (los que se pusieron a mano se respetan).
--  No toca el pollo 300: no lleva precio de franquicia, se pone a mano en la oficina.
--  Hacienda_Salidas usa el precio del producto 1, igual que sp_ActualizarFechaFranquicia.
--  No borra nada. Los joins incluyen Fecha para usar los indices (Ofertas, APicada y Hacienda_Salidas no tienen PK).
--
-- Para sacarlo: ver el final del archivo (DROP TRIGGER).
-- dbDatos tiene RECURSIVE_TRIGGERS apagado, asi que el UPDATE dentro de cada trigger no lo vuelve a disparar.

USE dbDatos;
GO

-- 0) Indice para la busqueda de precio (f_Precio_fr: TOP 1 por sucursal, producto y fecha).
--    Hoy Precios_Franquicia solo tiene la PK por Id y cada busqueda recorre toda la tabla.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Precios_Franquicia_Suc_Prod_Fecha' AND object_id = OBJECT_ID('dbo.Precios_Franquicia'))
	CREATE NONCLUSTERED INDEX IX_Precios_Franquicia_Suc_Prod_Fecha ON dbo.Precios_Franquicia (Id_Sucursales, Id_Productos, Fecha DESC) INCLUDE (Precio);
GO

-- 1) Movimientos
IF OBJECT_ID('dbo.trg_Ventas_CostoFr', 'TR') IS NOT NULL DROP TRIGGER dbo.trg_Ventas_CostoFr;
GO
CREATE TRIGGER dbo.trg_Ventas_CostoFr ON dbo.Ventas AFTER INSERT, UPDATE AS
BEGIN
	SET NOCOUNT ON;
	IF NOT EXISTS (SELECT 1 FROM inserted) RETURN;
	UPDATE T SET Costo_Franquicia = dbo.f_Precio_fr(T.Fecha, T.Id_Sucursales, T.Id_Productos)
	FROM dbo.Ventas T JOIN inserted i ON i.Fecha = T.Fecha AND i.Id = T.Id
	WHERE ISNULL(T.Costo_Franquicia, 0) = 0 AND T.Id_Productos <> 300
	  AND dbo.f_Precio_fr(T.Fecha, T.Id_Sucursales, T.Id_Productos) > 0;
END
GO

IF OBJECT_ID('dbo.trg_Stock_CostoFr', 'TR') IS NOT NULL DROP TRIGGER dbo.trg_Stock_CostoFr;
GO
CREATE TRIGGER dbo.trg_Stock_CostoFr ON dbo.Stock AFTER INSERT, UPDATE AS
BEGIN
	SET NOCOUNT ON;
	IF NOT EXISTS (SELECT 1 FROM inserted) RETURN;
	UPDATE T SET Costo_Franquicia = dbo.f_Precio_fr(T.Fecha, T.Id_Sucursales, T.Id_Productos)
	FROM dbo.Stock T JOIN inserted i ON i.Fecha = T.Fecha AND i.Id = T.Id
	WHERE ISNULL(T.Costo_Franquicia, 0) = 0 AND T.Id_Productos <> 300
	  AND dbo.f_Precio_fr(T.Fecha, T.Id_Sucursales, T.Id_Productos) > 0;
END
GO

IF OBJECT_ID('dbo.trg_Traslados_CostoFr', 'TR') IS NOT NULL DROP TRIGGER dbo.trg_Traslados_CostoFr;
GO
CREATE TRIGGER dbo.trg_Traslados_CostoFr ON dbo.Traslados AFTER INSERT, UPDATE AS
BEGIN
	SET NOCOUNT ON;
	IF NOT EXISTS (SELECT 1 FROM inserted) RETURN;
	UPDATE T SET Costo_SalidaFR = dbo.f_Precio_fr(T.Fecha, T.Suc_Salida, T.Id_Productos)
	FROM dbo.Traslados T JOIN inserted i ON i.Fecha = T.Fecha AND i.Id = T.Id
	WHERE ISNULL(T.Costo_SalidaFR, 0) = 0 AND T.Id_Productos <> 300
	  AND dbo.f_Precio_fr(T.Fecha, T.Suc_Salida, T.Id_Productos) > 0;
	UPDATE T SET Costo_EntradaFR = dbo.f_Precio_fr(T.Fecha, T.Suc_Entrada, T.Id_Productos)
	FROM dbo.Traslados T JOIN inserted i ON i.Fecha = T.Fecha AND i.Id = T.Id
	WHERE ISNULL(T.Costo_EntradaFR, 0) = 0 AND T.Id_Productos <> 300
	  AND dbo.f_Precio_fr(T.Fecha, T.Suc_Entrada, T.Id_Productos) > 0;
END
GO

IF OBJECT_ID('dbo.trg_Ofertas_CostoFr', 'TR') IS NOT NULL DROP TRIGGER dbo.trg_Ofertas_CostoFr;
GO
CREATE TRIGGER dbo.trg_Ofertas_CostoFr ON dbo.Ofertas AFTER INSERT, UPDATE AS
BEGIN
	SET NOCOUNT ON;
	IF NOT EXISTS (SELECT 1 FROM inserted) RETURN;
	UPDATE T SET Costo_Franquicia = dbo.f_Precio_fr(T.Fecha, T.ID_Sucursales, T.ID_Productos)
	FROM dbo.Ofertas T JOIN inserted i ON i.Fecha = T.Fecha AND i.Id = T.Id
	WHERE ISNULL(T.Costo_Franquicia, 0) = 0 AND T.ID_Productos <> 300
	  AND dbo.f_Precio_fr(T.Fecha, T.ID_Sucursales, T.ID_Productos) > 0;
END
GO

IF OBJECT_ID('dbo.trg_APicada_CostoFr', 'TR') IS NOT NULL DROP TRIGGER dbo.trg_APicada_CostoFr;
GO
CREATE TRIGGER dbo.trg_APicada_CostoFr ON dbo.APicada AFTER INSERT, UPDATE AS
BEGIN
	SET NOCOUNT ON;
	IF NOT EXISTS (SELECT 1 FROM inserted) RETURN;
	UPDATE T SET Costo_AFr = dbo.f_Precio_fr(T.Fecha, T.Id_Sucursales, T.Id_Productos_A)
	FROM dbo.APicada T JOIN inserted i ON i.Fecha = T.Fecha AND i.Id = T.Id
	WHERE ISNULL(T.Costo_AFr, 0) = 0 AND T.Id_Productos_A <> 300
	  AND dbo.f_Precio_fr(T.Fecha, T.Id_Sucursales, T.Id_Productos_A) > 0;
	UPDATE T SET Costo_SFR = dbo.f_Precio_fr(T.Fecha, T.Id_Sucursales, T.Id_Productos_S)
	FROM dbo.APicada T JOIN inserted i ON i.Fecha = T.Fecha AND i.Id = T.Id
	WHERE ISNULL(T.Costo_SFR, 0) = 0 AND T.Id_Productos_S <> 300
	  AND dbo.f_Precio_fr(T.Fecha, T.Id_Sucursales, T.Id_Productos_S) > 0;
END
GO

IF OBJECT_ID('dbo.trg_Hacienda_Salidas_CostoFr', 'TR') IS NOT NULL DROP TRIGGER dbo.trg_Hacienda_Salidas_CostoFr;
GO
CREATE TRIGGER dbo.trg_Hacienda_Salidas_CostoFr ON dbo.Hacienda_Salidas AFTER INSERT, UPDATE AS
BEGIN
	SET NOCOUNT ON;
	IF NOT EXISTS (SELECT 1 FROM inserted) RETURN;
	UPDATE T SET Costo_Franquicia = dbo.f_Precio_fr(T.Fecha, T.Id_Sucursales, 1)
	FROM dbo.Hacienda_Salidas T JOIN inserted i ON i.Fecha = T.Fecha AND i.Id_Sucursales = T.Id_Sucursales
	WHERE ISNULL(T.Costo_Franquicia, 0) = 0
	  AND dbo.f_Precio_fr(T.Fecha, T.Id_Sucursales, 1) > 0;
END
GO

-- 2) Al cargar precios
IF OBJECT_ID('dbo.trg_Precios_Franquicia_CompletarCeros', 'TR') IS NOT NULL DROP TRIGGER dbo.trg_Precios_Franquicia_CompletarCeros;
GO
CREATE TRIGGER dbo.trg_Precios_Franquicia_CompletarCeros ON dbo.Precios_Franquicia AFTER INSERT, UPDATE AS
BEGIN
	SET NOCOUNT ON;
	IF NOT EXISTS (SELECT 1 FROM inserted WHERE Precio > 0) RETURN;
	UPDATE T SET Costo_Franquicia = dbo.f_Precio_fr(T.Fecha, T.Id_Sucursales, T.Id_Productos)
	FROM dbo.Ventas T
	WHERE ISNULL(T.Costo_Franquicia, 0) = 0 AND T.Id_Productos <> 300
	  AND EXISTS (SELECT 1 FROM inserted i WHERE i.Id_Productos = T.Id_Productos AND i.Id_Sucursales = T.Id_Sucursales AND i.Fecha <= T.Fecha AND i.Precio > 0)
	  AND dbo.f_Precio_fr(T.Fecha, T.Id_Sucursales, T.Id_Productos) > 0;
	UPDATE T SET Costo_Franquicia = dbo.f_Precio_fr(T.Fecha, T.Id_Sucursales, T.Id_Productos)
	FROM dbo.Stock T
	WHERE ISNULL(T.Costo_Franquicia, 0) = 0 AND T.Id_Productos <> 300
	  AND EXISTS (SELECT 1 FROM inserted i WHERE i.Id_Productos = T.Id_Productos AND i.Id_Sucursales = T.Id_Sucursales AND i.Fecha <= T.Fecha AND i.Precio > 0)
	  AND dbo.f_Precio_fr(T.Fecha, T.Id_Sucursales, T.Id_Productos) > 0;
	UPDATE T SET Costo_SalidaFR = dbo.f_Precio_fr(T.Fecha, T.Suc_Salida, T.Id_Productos)
	FROM dbo.Traslados T
	WHERE ISNULL(T.Costo_SalidaFR, 0) = 0 AND T.Id_Productos <> 300
	  AND EXISTS (SELECT 1 FROM inserted i WHERE i.Id_Productos = T.Id_Productos AND i.Id_Sucursales = T.Suc_Salida AND i.Fecha <= T.Fecha AND i.Precio > 0)
	  AND dbo.f_Precio_fr(T.Fecha, T.Suc_Salida, T.Id_Productos) > 0;
	UPDATE T SET Costo_EntradaFR = dbo.f_Precio_fr(T.Fecha, T.Suc_Entrada, T.Id_Productos)
	FROM dbo.Traslados T
	WHERE ISNULL(T.Costo_EntradaFR, 0) = 0 AND T.Id_Productos <> 300
	  AND EXISTS (SELECT 1 FROM inserted i WHERE i.Id_Productos = T.Id_Productos AND i.Id_Sucursales = T.Suc_Entrada AND i.Fecha <= T.Fecha AND i.Precio > 0)
	  AND dbo.f_Precio_fr(T.Fecha, T.Suc_Entrada, T.Id_Productos) > 0;
	UPDATE T SET Costo_Franquicia = dbo.f_Precio_fr(T.Fecha, T.ID_Sucursales, T.ID_Productos)
	FROM dbo.Ofertas T
	WHERE ISNULL(T.Costo_Franquicia, 0) = 0 AND T.ID_Productos <> 300
	  AND EXISTS (SELECT 1 FROM inserted i WHERE i.Id_Productos = T.ID_Productos AND i.Id_Sucursales = T.ID_Sucursales AND i.Fecha <= T.Fecha AND i.Precio > 0)
	  AND dbo.f_Precio_fr(T.Fecha, T.ID_Sucursales, T.ID_Productos) > 0;
	UPDATE T SET Costo_AFr = dbo.f_Precio_fr(T.Fecha, T.Id_Sucursales, T.Id_Productos_A)
	FROM dbo.APicada T
	WHERE ISNULL(T.Costo_AFr, 0) = 0 AND T.Id_Productos_A <> 300
	  AND EXISTS (SELECT 1 FROM inserted i WHERE i.Id_Productos = T.Id_Productos_A AND i.Id_Sucursales = T.Id_Sucursales AND i.Fecha <= T.Fecha AND i.Precio > 0)
	  AND dbo.f_Precio_fr(T.Fecha, T.Id_Sucursales, T.Id_Productos_A) > 0;
	UPDATE T SET Costo_SFR = dbo.f_Precio_fr(T.Fecha, T.Id_Sucursales, T.Id_Productos_S)
	FROM dbo.APicada T
	WHERE ISNULL(T.Costo_SFR, 0) = 0 AND T.Id_Productos_S <> 300
	  AND EXISTS (SELECT 1 FROM inserted i WHERE i.Id_Productos = T.Id_Productos_S AND i.Id_Sucursales = T.Id_Sucursales AND i.Fecha <= T.Fecha AND i.Precio > 0)
	  AND dbo.f_Precio_fr(T.Fecha, T.Id_Sucursales, T.Id_Productos_S) > 0;
	UPDATE T SET Costo_Franquicia = dbo.f_Precio_fr(T.Fecha, T.Id_Sucursales, 1)
	FROM dbo.Hacienda_Salidas T
	WHERE ISNULL(T.Costo_Franquicia, 0) = 0
	  AND EXISTS (SELECT 1 FROM inserted i WHERE i.Id_Productos = 1 AND i.Id_Sucursales = T.Id_Sucursales AND i.Fecha <= T.Fecha AND i.Precio > 0)
	  AND dbo.f_Precio_fr(T.Fecha, T.Id_Sucursales, 1) > 0;
END
GO

/* Para sacarlo:
DROP TRIGGER dbo.trg_Ventas_CostoFr;
DROP TRIGGER dbo.trg_Stock_CostoFr;
DROP TRIGGER dbo.trg_Traslados_CostoFr;
DROP TRIGGER dbo.trg_Ofertas_CostoFr;
DROP TRIGGER dbo.trg_APicada_CostoFr;
DROP TRIGGER dbo.trg_Hacienda_Salidas_CostoFr;
DROP TRIGGER dbo.trg_Precios_Franquicia_CompletarCeros;
-- (el indice IX_Precios_Franquicia_Suc_Prod_Fecha se puede dejar)
*/
