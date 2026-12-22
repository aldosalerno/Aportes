-- 002 Actualización Aportes: casos 27390956296 y 27391133196 (SR 1, con aportes, la simulación los pasa a 20).
-- Solo lectura. Base: AfiliacionesDB (y DgiDB en la consulta 6). SQL Server 2008 R2.
USE AfiliacionesDB;
SET NOCOUNT ON;

DECLARE @Cuiles TABLE (nCuil DECIMAL(11) PRIMARY KEY);
INSERT INTO @Cuiles VALUES (27390956296);
INSERT INTO @Cuiles VALUES (27391133196);

-- 1. Titular (orden 0) y última modificación
SELECT 'Titular' AS Consulta, t.nCuil, t.nSituacionRevista, t.dFechaTope, t.dFechaNacimiento, t.dFechaAltaOS,
       t.dFUM, t.sCodSistProceso, t.sCodUsuario
FROM   Titular t WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = t.nCuil
WHERE  t.nOrden = 0
ORDER BY t.nCuil;

-- 2. TitularPadron: vínculos del CUIL (el principal es sPrimario = '1'), en el orden en que los lee el 002
SELECT 'TitularPadron' AS Consulta, tp.nCuil, tp.nCuit, tp.nSucursal, tp.sPrimario, tp.nClase, tp.sUltAporte,
       CASE WHEN EXISTS (SELECT 1 FROM PadronART a WITH (NOLOCK) WHERE a.nCuit = tp.nCuit) THEN 'S' ELSE 'N' END AS EsArt
FROM   TitularPadron tp WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = tp.nCuil
ORDER BY tp.nCuil, tp.nCuit, tp.nSucursal;

-- 3. DgiAA: aportes informados. El 002 no cuenta los de ART ni los de CUIL igual a CUIT (monotributo)
SELECT 'DgiAA' AS Consulta, d.nCuil, d.nCuit, d.sPeriodo,
       CASE WHEN d.nCuil = d.nCuit THEN 'S' ELSE 'N' END AS CuilIgualCuit,
       CASE WHEN EXISTS (SELECT 1 FROM PadronART a WITH (NOLOCK) WHERE a.nCuit = d.nCuit) THEN 'S' ELSE 'N' END AS EsArt,
       CASE WHEN EXISTS (SELECT 1 FROM Padron p WITH (NOLOCK) WHERE p.nCuit = d.nCuit AND p.nSucursal = 0) THEN 'S' ELSE 'N' END AS EnPadron,
       CASE WHEN EXISTS (SELECT 1 FROM TitularPadron tp WITH (NOLOCK) WHERE tp.nCuil = d.nCuil AND tp.nCuit = d.nCuit) THEN 'S' ELSE 'N' END AS VinculoExiste
FROM   DgiAA d WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = d.nCuil
ORDER BY d.nCuil, d.nCuit;

-- 4. Intocables
SELECT 'Intocables' AS Consulta, i.nCuil, i.nOrden, i.sAportes, i.sObservaciones
FROM   Intocables i WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = i.nCuil
ORDER BY i.nCuil, i.nOrden;

-- 5. Convenio de pagos de los empleadores del CUIL (decide 20 o 22 en "sin aportes")
SELECT 'Padron' AS Consulta, tp.nCuil, p.nCuit, p.lConversacionPagos
FROM   TitularPadron tp WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = tp.nCuil
JOIN   Padron p WITH (NOLOCK) ON p.nCuit = tp.nCuit AND p.nSucursal = 0
ORDER BY tp.nCuil, p.nCuit;

-- 6. Pagos de monotributo (DgiDB): con pago del mes anterior o posterior, el 002 pasa de 1 a 20
SELECT 'PagosMonotributo' AS Consulta, m.nCuil, MAX(m.sPeriodo) AS UltimoPeriodo, COUNT(*) AS Pagos
FROM   DgiDB.dbo.PagosMonotributo m WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = m.nCuil
GROUP BY m.nCuil;

-- 7. Hasta qué período llega DgiAA: cantidad de vínculos CUIL-CUIT por último período informado (desde 202601)
SELECT 'DgiAA por periodo' AS Consulta, d.sPeriodo, COUNT(*) AS Vinculos
FROM   DgiAA d WITH (NOLOCK)
WHERE  d.sPeriodo >= '202601'
GROUP BY d.sPeriodo
ORDER BY d.sPeriodo;

-- 8. Salida: la tabla que lee el Clarion como DgiAA
SELECT 'Salida' AS Consulta, s.nCuil, s.nCuit, s.sPeriodo
FROM   Salida s WITH (NOLOCK)
WHERE  s.nCuil IN (27390956296, 27391133196)
ORDER BY s.nCuil, s.nCuit;

-- 9. Aportes de DgiDB (detalle por período y concepto), desde 202601
SELECT 'DgiDB.Aportes' AS Consulta, a.*
FROM   DgiDB.dbo.Aportes a WITH (NOLOCK)
WHERE  a.nCuil IN (27390956296, 27391133196) AND a.sPeriodo >= '202601'
ORDER BY a.nCuil, a.sPeriodo, a.nCuit;
