-- 002 Actualización Aportes: CUIL sin aportes vigentes pero con DDJJ reciente.
--   27965474124: la simulación lo pasa de 1 a 20; el área informa DDJJ de 10/2026.
--   27391133196: caso del informe del 17/11/2026 (último aporte 07/2026); ¿tiene DDJJ posterior?
-- Solo lectura. Bases: AfiliacionesDB y DgiDB. SQL Server 2008 R2.
USE AfiliacionesDB;
SET NOCOUNT ON;

DECLARE @Cuiles TABLE (nCuil DECIMAL(11) PRIMARY KEY);
INSERT INTO @Cuiles VALUES (27965474124);
INSERT INTO @Cuiles VALUES (27391133196);

-- 1. Titular (orden 0)
SELECT 'Titular' AS Consulta, t.nCuil, t.nSituacionRevista, t.dFechaTope, t.dFechaAltaOS, t.dFUM, t.sCodSistProceso, t.sCodUsuario
FROM   Titular t WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = t.nCuil
WHERE  t.nOrden = 0
ORDER BY t.nCuil;

-- 2. TitularPadron: vínculos en el orden en que los lee el 002
SELECT 'TitularPadron' AS Consulta, tp.nCuil, tp.nCuit, tp.nSucursal, tp.sPrimario, tp.nClase, tp.sUltAporte
FROM   TitularPadron tp WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = tp.nCuil
ORDER BY tp.nCuil, tp.nCuit, tp.nSucursal;

-- 3. DgiAA: lo que lee el 002
SELECT 'DgiAA' AS Consulta, d.nCuil, d.nCuit, d.sPeriodo,
       CASE WHEN d.nCuil = d.nCuit THEN 'S' ELSE 'N' END AS CuilIgualCuit,
       CASE WHEN EXISTS (SELECT 1 FROM PadronART a WITH (NOLOCK) WHERE a.nCuit = d.nCuit) THEN 'S' ELSE 'N' END AS EsArt,
       CASE WHEN EXISTS (SELECT 1 FROM TitularPadron tp WITH (NOLOCK) WHERE tp.nCuil = d.nCuil AND tp.nCuit = d.nCuit) THEN 'S' ELSE 'N' END AS VinculoExiste
FROM   DgiAA d WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = d.nCuil
ORDER BY d.nCuil, d.nCuit;

-- 4. DgiDB.Aportes: detalle de aportes desde 202601 (nCuil = trabajador, nCuit = empleador)
SELECT 'DgiDB.Aportes' AS Consulta, a.nCuil, a.nCuit, a.sPeriodo, a.sConcepto, a.nImporte, a.dFechaCarga, a.dprocesado
FROM   DgiDB.dbo.Aportes a WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = a.nCuil
WHERE  a.sPeriodo >= '202601'
ORDER BY a.nCuil, a.sPeriodo, a.nCuit;

-- 5. DgiDB.RA: DDJJ por trabajador desde 202601 (BajaPorFaltaDDJJ excluye modalidades 027 y 099)
SELECT 'DgiDB.RA' AS Consulta, r.*
FROM   DgiDB.dbo.RA r WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = r.nCuil
WHERE  r.sPeriodo >= '202601'
ORDER BY r.nCuil, r.sPeriodo;

-- 6. Hasta qué período llega RA (cantidad de filas por período, desde 202605)
SELECT 'RA por periodo' AS Consulta, r.sPeriodo, COUNT(*) AS Filas
FROM   DgiDB.dbo.RA r WITH (NOLOCK)
WHERE  r.sPeriodo >= '202605'
GROUP BY r.sPeriodo
ORDER BY r.sPeriodo;

-- 7. Titulares en situación 1 con fecha tope de hoy en adelante, y en 21 (gracia) para comparar
SELECT 'SR1 con tope vigente' AS Consulta, COUNT(*) AS Titulares, MIN(dFechaTope) AS TopeMin, MAX(dFechaTope) AS TopeMax
FROM   Titular WITH (NOLOCK)
WHERE  nOrden = 0 AND nSituacionRevista = 1 AND dFechaTope >= CONVERT(date, GETDATE());
SELECT 'SR21 con tope vigente' AS Consulta, COUNT(*) AS Titulares
FROM   Titular WITH (NOLOCK)
WHERE  nOrden = 0 AND nSituacionRevista = 21 AND dFechaTope >= CONVERT(date, GETDATE());
