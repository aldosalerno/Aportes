-- 002 Actualización Aportes: otros cuatro casos marcados en la simulación del 13/11/2026.
--   20402289334 y 20408491410: pasan de 21 a 20 por CUIT nuevo (nota "MAL").
--   27390597032 y 27392764025: pasan de 1 a 20 por sin aportes (nota "desempleo pero primario en otro cuit").
-- Solo lectura. Base: AfiliacionesDB (y DgiDB). SQL Server 2008 R2.
USE AfiliacionesDB;
SET NOCOUNT ON;

DECLARE @Cuiles TABLE (nCuil DECIMAL(11) PRIMARY KEY);
INSERT INTO @Cuiles VALUES (20402289334);
INSERT INTO @Cuiles VALUES (20408491410);
INSERT INTO @Cuiles VALUES (27390597032);
INSERT INTO @Cuiles VALUES (27392764025);

-- 1. Titular (orden 0), fecha tope y última modificación
SELECT 'Titular' AS Consulta, t.nCuil, t.nSituacionRevista, t.dFechaTope, t.dFechaNacimiento, t.dFechaAltaOS,
       t.dFUM, t.sCodSistProceso, t.sCodUsuario
FROM   Titular t WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = t.nCuil
WHERE  t.nOrden = 0
ORDER BY t.nCuil;

-- 2. TitularPadron: vínculos del CUIL en el orden en que los lee el 002
SELECT 'TitularPadron' AS Consulta, tp.nCuil, tp.nCuit, tp.nSucursal, tp.sPrimario, tp.nClase, tp.sUltAporte, tp.dFechaIngreso,
       CASE WHEN EXISTS (SELECT 1 FROM PadronART a WITH (NOLOCK) WHERE a.nCuit = tp.nCuit) THEN 'S' ELSE 'N' END AS EsArt
FROM   TitularPadron tp WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = tp.nCuil
ORDER BY tp.nCuil, tp.nCuit, tp.nSucursal;

-- 3. DgiAA: lo que lee el 002
SELECT 'DgiAA' AS Consulta, d.nCuil, d.nCuit, d.sPeriodo,
       CASE WHEN d.nCuil = d.nCuit THEN 'S' ELSE 'N' END AS CuilIgualCuit,
       CASE WHEN EXISTS (SELECT 1 FROM PadronART a WITH (NOLOCK) WHERE a.nCuit = d.nCuit) THEN 'S' ELSE 'N' END AS EsArt,
       CASE WHEN EXISTS (SELECT 1 FROM Padron p WITH (NOLOCK) WHERE p.nCuit = d.nCuit AND p.nSucursal = 0) THEN 'S' ELSE 'N' END AS EnPadron,
       CASE WHEN EXISTS (SELECT 1 FROM TitularPadron tp WITH (NOLOCK) WHERE tp.nCuil = d.nCuil AND tp.nCuit = d.nCuit) THEN 'S' ELSE 'N' END AS VinculoExiste
FROM   DgiAA d WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = d.nCuil
ORDER BY d.nCuil, d.nCuit;

-- 4. DgiDB.Aportes: detalle de AFIP desde 202601 (nCuil = trabajador, nCuit = empleador)
SELECT 'DgiDB.Aportes' AS Consulta, a.nCuil, a.nCuit, a.sPeriodo, a.sConcepto, a.nImporte, a.dFechaCarga, a.dprocesado
FROM   DgiDB.dbo.Aportes a WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = a.nCuil
WHERE  a.sPeriodo >= '202601'
ORDER BY a.nCuil, a.sPeriodo, a.nCuit;

-- 5. Intocables
SELECT 'Intocables' AS Consulta, i.nCuil, i.nOrden, i.sAportes, i.sObservaciones
FROM   Intocables i WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = i.nCuil
ORDER BY i.nCuil, i.nOrden;

-- 6. Convenio de pagos de los empleadores del CUIL
SELECT 'Padron' AS Consulta, tp.nCuil, p.nCuit, p.lConversacionPagos
FROM   TitularPadron tp WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = tp.nCuil
JOIN   Padron p WITH (NOLOCK) ON p.nCuit = tp.nCuit AND p.nSucursal = 0
ORDER BY tp.nCuil, p.nCuit;

-- 7. Pagos de monotributo (DgiDB)
SELECT 'PagosMonotributo' AS Consulta, m.nCuil, MAX(m.sPeriodo) AS UltimoPeriodo, COUNT(*) AS Pagos
FROM   DgiDB.dbo.PagosMonotributo m WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = m.nCuil
GROUP BY m.nCuil;

-- 8. Cápitas de desempleo (WebDB, la tabla que usa el 025): ¿cobran desempleo?
SELECT 'Capitas' AS Consulta, k.CUIL, k.Periodo, k.DocumentoID, k.NroDocumento
FROM   WebDB.dbo.Capitas k WITH (NOLOCK)
WHERE  k.CUIL IN (27390597032, 27392764025)
ORDER BY k.CUIL, k.Periodo;

-- 9. Último período de cápitas cargado
SELECT 'Capitas max' AS Consulta, MAX(Periodo) AS UltimoPeriodo FROM WebDB.dbo.Capitas WITH (NOLOCK);
