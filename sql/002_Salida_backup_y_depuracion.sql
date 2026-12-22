-- =====================================================================================
-- 002 · Actualización de Aportes: copia de respaldo y depuración de AfiliacionesDB.dbo.Salida
-- Deja los últimos 10 años (consulta C11: contados desde el mes en que se corre).
-- Los períodos mal cargados (vacíos o con letras) NO se borran: se cuentan (consulta C12).
--
-- SQL Server 2008 R2. Se corre a mano en SSMS, UN PASO POR VEZ: seleccionar el bloque del
-- paso y F5. Todos los nombres van con la base adelante (AfiliacionesDB.dbo.Salida): nunca
-- toca la Salida de DesarrolloDB, aunque SSMS esté parado en otra base.
--
-- Antes de empezar: que no esté corriendo la carga de aportes (dgi2019) ni el 002. Mejor fuera
-- de horario: el borrado genera mucho log de transacciones.
-- =====================================================================================


-- -------------------------------------------------------------------------------------
-- PASO 0 · Tamaño actual de Salida (solo lectura)
-- La copia del PASO 1 ocupa lo mismo que "reserved": tiene que haber ese espacio libre.
-- -------------------------------------------------------------------------------------
USE AfiliacionesDB;
EXEC sp_spaceused N'dbo.Salida';
EXEC sp_spaceused;


-- -------------------------------------------------------------------------------------
-- PASO 1 · Copia de respaldo: AfiliacionesDB.dbo.Salida_bk_20261204
-- Si la copia ya existe no la pisa. Al final las dos cantidades tienen que ser iguales.
-- -------------------------------------------------------------------------------------
IF OBJECT_ID(N'AfiliacionesDB.dbo.Salida_bk_20261204', N'U') IS NOT NULL
    RAISERROR(N'La copia AfiliacionesDB.dbo.Salida_bk_20261204 ya existe: no se vuelve a copiar.', 10, 1);
ELSE
    SELECT * INTO AfiliacionesDB.dbo.Salida_bk_20261204 FROM AfiliacionesDB.dbo.Salida;

SELECT (SELECT COUNT_BIG(*) FROM AfiliacionesDB.dbo.Salida)             AS FilasSalida,
       (SELECT COUNT_BIG(*) FROM AfiliacionesDB.dbo.Salida_bk_20261204) AS FilasCopia;


-- -------------------------------------------------------------------------------------
-- PASO 2 · Qué se borraría (solo lectura)
-- Primer resultado: desde qué período se conserva. Segundo: filas por año y si se borran.
-- Tercero: filas con el período mal cargado (no se borran).
-- -------------------------------------------------------------------------------------
DECLARE @corte char(6);
SET @corte = CONVERT(char(6), DATEADD(YEAR, -10, GETDATE()), 112);   -- AAAAMM de hace 10 años

SELECT @corte AS SeConservaDesde;

SELECT LEFT(sPeriodo, 4)                                         AS Anio,
       CASE WHEN sPeriodo < @corte THEN 'Se borra' ELSE 'Queda' END AS Destino,
       COUNT_BIG(*)                                              AS Filas
FROM   AfiliacionesDB.dbo.Salida
WHERE  sPeriodo LIKE '[12][0-9][0-9][0-9][01][0-9]'
GROUP BY LEFT(sPeriodo, 4), CASE WHEN sPeriodo < @corte THEN 'Se borra' ELSE 'Queda' END
ORDER BY Anio, Destino;

SELECT COUNT_BIG(*) AS FilasPeriodoMalCargado
FROM   AfiliacionesDB.dbo.Salida
WHERE  sPeriodo IS NULL OR sPeriodo NOT LIKE '[12][0-9][0-9][0-9][01][0-9]';


-- -------------------------------------------------------------------------------------
-- PASO 3 · Borrado por tandas de 50.000 filas
-- No arranca si falta la copia del PASO 1 o está vacía. Al final muestra cuántas borró.
-- -------------------------------------------------------------------------------------
DECLARE @corte3 char(6), @borradas int, @total bigint;
SET @corte3 = CONVERT(char(6), DATEADD(YEAR, -10, GETDATE()), 112);
SET @borradas = 1;
SET @total = 0;

IF OBJECT_ID(N'AfiliacionesDB.dbo.Salida_bk_20261204', N'U') IS NULL
BEGIN
    RAISERROR(N'Falta la copia AfiliacionesDB.dbo.Salida_bk_20261204: correr primero el PASO 1.', 16, 1);
    RETURN;
END

IF NOT EXISTS (SELECT 1 FROM AfiliacionesDB.dbo.Salida_bk_20261204)
BEGIN
    RAISERROR(N'La copia AfiliacionesDB.dbo.Salida_bk_20261204 está vacía: no se borra nada.', 16, 1);
    RETURN;
END

WHILE @borradas > 0
BEGIN
    DELETE TOP (50000) FROM AfiliacionesDB.dbo.Salida
    WHERE  sPeriodo LIKE '[12][0-9][0-9][0-9][01][0-9]'
      AND  sPeriodo < @corte3;

    SET @borradas = @@ROWCOUNT;
    SET @total = @total + @borradas;
END

SELECT @corte3 AS SeConservoDesde, @total AS FilasBorradas;


-- -------------------------------------------------------------------------------------
-- PASO 4 · Control después del borrado (solo lectura)
-- El período más viejo tiene que ser igual o posterior a SeConservoDesde del PASO 3.
-- -------------------------------------------------------------------------------------
SELECT COUNT_BIG(*)  AS FilasSalida,
       MIN(sPeriodo) AS PeriodoMasViejo,
       MAX(sPeriodo) AS PeriodoMasNuevo
FROM   AfiliacionesDB.dbo.Salida
WHERE  sPeriodo LIKE '[12][0-9][0-9][0-9][01][0-9]';
