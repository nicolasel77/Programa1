-- Completa Ofertas.Costo_Franquicia en 0/NULL cuando hoy hay precio de franquicia (2026-12-14).
-- Por defecto SOLO MUESTRA lo que cambiaria. Para grabar, poner @Simular = 0.
SET NOCOUNT ON;
DECLARE @Simular bit; SET @Simular = 1;
DECLARE @Desde date; SET @Desde = '20261001';

SELECT O.Id, O.Fecha, O.ID_Sucursales, O.ID_Productos, O.Descripcion, O.Kilos, O.Costo_Franquicia AS actual,
       dbo.f_Precio_fr(O.Fecha, O.ID_Sucursales, O.ID_Productos) AS nuevo
FROM Ofertas O
WHERE O.Fecha >= @Desde AND ISNULL(O.Costo_Franquicia, 0) = 0
  AND dbo.f_Precio_fr(O.Fecha, O.ID_Sucursales, O.ID_Productos) > 0
ORDER BY O.Fecha, O.ID_Sucursales, O.ID_Productos;

IF @Simular = 0
BEGIN
    BEGIN TRAN;
    UPDATE O SET Costo_Franquicia = dbo.f_Precio_fr(O.Fecha, O.ID_Sucursales, O.ID_Productos)
    FROM Ofertas O
    WHERE O.Fecha >= @Desde AND ISNULL(O.Costo_Franquicia, 0) = 0
      AND dbo.f_Precio_fr(O.Fecha, O.ID_Sucursales, O.ID_Productos) > 0;
    PRINT CAST(@@ROWCOUNT AS varchar(10)) + ' ofertas actualizadas';
    COMMIT;
END
