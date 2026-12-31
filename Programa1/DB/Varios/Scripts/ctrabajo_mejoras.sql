/*  Capital de Trabajo: mejoras a los renglones de CTrabajo (31/12/2026). Base: dbDatos.

    1. Guarda una copia completa en CTrabajo_Respaldo_20261231.
    2. Agrega a Activos las cajas de Mercado Pago y las que faltaban: 7, 13, 15, 21 y 22.
    3. Agrega "Otras Cajas": suma cualquier caja que no tenga renglón propio, para que una caja nueva
       no quede afuera. Hoy da 0 y no se ve. Si a una caja se le agrega un renglón propio, sumar su Id a la lista.
       La 6 (CCte Tierra Mojada) queda excluida a propósito: es de otra empresa.
    4. Stock Corrales: compara fechas en lugar de números de semana del año, que fallan en el cambio de año.

    Se puede correr más de una vez. Para volver atrás: ctrabajo_mejoras_volver_atras.sql
*/
USE dbDatos;
SET XACT_ABORT ON;
SET NOCOUNT ON;

IF OBJECT_ID('dbo.CTrabajo_Respaldo_20261231') IS NULL
    SELECT * INTO dbo.CTrabajo_Respaldo_20261231 FROM dbo.CTrabajo;

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO dbo.CTrabajo (Texto, SQL_Consulta, Link, Tipo, Multiplicador, Orden, Detalle, Arbol, Sumar_Columna, ID_Capital)
    SELECT n.Texto, n.Consulta, '', 0, 1, n.Orden, '', '', '', n.ID_Capital
    FROM (
        SELECT 'Caja Meat MP' Texto, 'SELECT dbo.f_SaldoCaja({vFechaFin}, 21)' Consulta, 1.90 Orden, 55 ID_Capital
        UNION ALL SELECT 'Caja Lhomar MP',        'SELECT dbo.f_SaldoCaja({vFechaFin}, 22)', 1.91, 56
        UNION ALL SELECT 'Caja Molleda MP',       'SELECT dbo.f_SaldoCaja({vFechaFin}, 7)',  1.92, 57
        UNION ALL SELECT 'Caja Lhomar Provincia', 'SELECT dbo.f_SaldoCaja({vFechaFin}, 13)', 1.93, 58
        UNION ALL SELECT 'Caja Lhomar Carnika',   'SELECT dbo.f_SaldoCaja({vFechaFin}, 15)', 1.94, 59
        UNION ALL SELECT 'Otras Cajas',
            'SELECT ROUND(SUM(dbo.f_SaldoCaja({vFechaFin}, Id)), 0) FROM Cajas WHERE Id NOT IN (1,2,3,4,5,6,7,9,11,13,14,15,16,17,18,19,20,21,22)', 1.99, 60
    ) n
    WHERE NOT EXISTS (SELECT 1 FROM dbo.CTrabajo c WHERE c.Texto = n.Texto AND c.Tipo = 0);

    UPDATE dbo.CTrabajo
    SET SQL_Consulta = 'SELECT SUM(F.Kilos*F.Costo_Final) Total_Compra FROM vw_Faena F INNER JOIN NBoletas B ON B.NBoleta = F.NBoleta WHERE F.Fecha > {vFechaFin} AND B.Fecha BETWEEN {vFecha} AND {vFechaFin}'
    WHERE Texto = 'Stock Corrales' AND Tipo = 0;

    IF @@ROWCOUNT <> 1 RAISERROR('Se esperaba un solo renglón Stock Corrales.', 16, 1);

    IF (SELECT COUNT(*) FROM dbo.CTrabajo) <> (SELECT COUNT(*) FROM dbo.CTrabajo_Respaldo_20261231) + 6
        RAISERROR('La cantidad de renglones no es la esperada.', 16, 1);

    COMMIT TRANSACTION;
    PRINT 'OK: CTrabajo actualizada.';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    DECLARE @msg nvarchar(2048);
    SET @msg = ERROR_MESSAGE();
    RAISERROR('No se cambió nada: %s', 16, 1, @msg);
END CATCH;
