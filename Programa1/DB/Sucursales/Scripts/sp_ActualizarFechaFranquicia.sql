-- sp_ActualizarFechaFranquicia (2026-12-14)
-- Recalcula los costos franquicia de una sucursal desde una fecha (boton "Actualizar franquicia" de frmPreciosMen).
-- Cambios respecto de la version anterior:
--   * Ahora tambien actualiza Ofertas (antes quedaban en 0 si el precio se cargaba despues de grabar la oferta).
--   * Si no hay precio graba 0 en vez de NULL (ISNULL), igual que lo que graban la web y Programa1.
ALTER PROCEDURE dbo.sp_ActualizarFechaFranquicia
	@F date, @S int
AS
BEGIN
	SET NOCOUNT ON;

	UPDATE Traslados SET Costo_SalidaFR = ISNULL(
		(SELECT TOP 1 p.Precio FROM Precios_Franquicia p WHERE p.Id_Productos = Traslados.Id_Productos AND p.Id_Sucursales = @S AND p.Fecha <= Traslados.Fecha ORDER BY p.Fecha DESC), 0)
	WHERE Fecha >= @F AND Suc_Salida = @S

	UPDATE Traslados SET Costo_EntradaFR = ISNULL(
		(SELECT TOP 1 p.Precio FROM Precios_Franquicia p WHERE p.Id_Productos = Traslados.Id_Productos AND p.Id_Sucursales = @S AND p.Fecha <= Traslados.Fecha ORDER BY p.Fecha DESC), 0)
	WHERE Fecha >= @F AND Suc_Entrada = @S

	UPDATE Ventas SET Costo_Franquicia = ISNULL(
		(SELECT TOP 1 p.Precio FROM Precios_Franquicia p WHERE p.Id_Productos = Ventas.Id_Productos AND p.Id_Sucursales = @S AND p.Fecha <= Ventas.Fecha ORDER BY p.Fecha DESC), 0)
	WHERE Fecha >= @F AND Id_Sucursales = @S

	UPDATE Hacienda_Salidas SET Costo_Franquicia = ISNULL(
		(SELECT TOP 1 p.Precio FROM Precios_Franquicia p WHERE p.Id_Productos = 1 AND p.Id_Sucursales = @S AND p.Fecha <= Hacienda_Salidas.Fecha ORDER BY p.Fecha DESC), 0)
	WHERE Fecha >= @F AND Id_Sucursales = @S

	UPDATE Stock SET Costo_Franquicia = ISNULL(
		(SELECT TOP 1 p.Precio FROM Precios_Franquicia p WHERE p.Id_Productos = Stock.Id_Productos AND p.Id_Sucursales = @S AND p.Fecha <= Stock.Fecha ORDER BY p.Fecha DESC), 0)
	WHERE Fecha >= @F AND Id_Sucursales = @S

	UPDATE Ofertas SET Costo_Franquicia = ISNULL(
		(SELECT TOP 1 p.Precio FROM Precios_Franquicia p WHERE p.Id_Productos = Ofertas.ID_Productos AND p.Id_Sucursales = @S AND p.Fecha <= Ofertas.Fecha ORDER BY p.Fecha DESC), 0)
	WHERE Fecha >= @F AND ID_Sucursales = @S
END
