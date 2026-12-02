-- Recalcula Ventas.Costo_Franquicia en 0 cuando la lista de franquicia tiene precio.
-- NO lo corre Claude. Primero correr con @Grabar = 0 (solo muestra), revisar, y despues con @Grabar = 1.
-- No toca el pollo 300 mientras no tenga precio en Precios_Franquicia (f_Precio_fr da 0).
DECLARE @Desde date = '20261130';
DECLARE @Grabar bit = 0;

SELECT V.Id, V.Fecha, V.Id_Sucursales, V.Id_Productos, V.Descripcion, V.Kilos, V.Costo_Franquicia AS actual,
       dbo.f_Precio_fr(V.Fecha, V.Id_Sucursales, V.Id_Productos) AS nuevo
FROM Ventas V
WHERE V.Fecha >= @Desde AND ISNULL(V.Costo_Franquicia, 0) = 0
  AND dbo.f_Precio_fr(V.Fecha, V.Id_Sucursales, V.Id_Productos) > 0
ORDER BY V.Fecha, V.Id_Sucursales, V.Id_Productos;

IF @Grabar = 1
BEGIN
    UPDATE V SET Costo_Franquicia = dbo.f_Precio_fr(V.Fecha, V.Id_Sucursales, V.Id_Productos)
    FROM Ventas V
    WHERE V.Fecha >= @Desde AND ISNULL(V.Costo_Franquicia, 0) = 0
      AND dbo.f_Precio_fr(V.Fecha, V.Id_Sucursales, V.Id_Productos) > 0;
    PRINT CONVERT(varchar, @@ROWCOUNT) + ' ventas actualizadas';
END
