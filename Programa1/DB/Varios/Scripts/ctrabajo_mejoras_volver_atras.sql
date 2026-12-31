/*  Deshace ctrabajo_mejoras.sql: deja CTrabajo como estaba en CTrabajo_Respaldo_20261231.
    Ojo: también se pierde cualquier cambio hecho a CTrabajo después de esa copia. */
USE dbDatos;
SET XACT_ABORT ON;
SET NOCOUNT ON;

IF OBJECT_ID('dbo.CTrabajo_Respaldo_20261231') IS NULL
    RAISERROR('No existe la copia CTrabajo_Respaldo_20261231.', 16, 1);
ELSE
BEGIN
    BEGIN TRANSACTION;
    DELETE FROM dbo.CTrabajo;
    INSERT INTO dbo.CTrabajo SELECT * FROM dbo.CTrabajo_Respaldo_20261231;
    COMMIT TRANSACTION;
    PRINT 'OK: CTrabajo como estaba.';
END;
