-- 002 Actualización Aportes: casos 20041821141, 20043058399 (jubilados) y 27961010700 (doméstica).
-- Solo lectura. Base: AfiliacionesDB. SQL Server 2008 R2.
USE AfiliacionesDB;
SET NOCOUNT ON;

DECLARE @Cuiles TABLE (nCuil DECIMAL(11) PRIMARY KEY);
INSERT INTO @Cuiles VALUES (20041821141);
INSERT INTO @Cuiles VALUES (20043058399);
INSERT INTO @Cuiles VALUES (27961010700);

-- 1. Titular (orden 0)
SELECT 'Titular' AS Consulta, t.nCuil, t.nSituacionRevista, t.dFechaTope, t.dFechaNacimiento, t.dFechaAltaOS
FROM   Titular t WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = t.nCuil
WHERE  t.nOrden = 0
ORDER BY t.nCuil;

-- 2. TitularPadron: vínculos del CUIL (el primario es sPrimario = '1')
SELECT 'TitularPadron' AS Consulta, tp.nCuil, tp.nCuit, tp.nSucursal, tp.sPrimario, tp.nClase, tp.sUltAporte
FROM   TitularPadron tp WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = tp.nCuil
ORDER BY tp.nCuil, tp.nCuit;

-- 3. DgiAA: aportes informados y si el CUIT está en Padron (sucursal 0), en PadronART y en el padrón del CUIL
SELECT 'DgiAA' AS Consulta, d.nCuil, d.nCuit, d.sPeriodo,
       CASE WHEN EXISTS (SELECT 1 FROM Padron p WITH (NOLOCK) WHERE p.nCuit = d.nCuit AND p.nSucursal = 0) THEN 'S' ELSE 'N' END AS EnPadron,
       CASE WHEN EXISTS (SELECT 1 FROM PadronART a WITH (NOLOCK) WHERE a.nCuit = d.nCuit) THEN 'S' ELSE 'N' END AS EnPadronArt,
       CASE WHEN EXISTS (SELECT 1 FROM TitularPadron tp WITH (NOLOCK) WHERE tp.nCuil = d.nCuil AND tp.nCuit = d.nCuit) THEN 'S' ELSE 'N' END AS VinculoExiste
FROM   DgiAA d WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = d.nCuil
ORDER BY d.nCuil, d.nCuit;

-- 4. Intocables
SELECT 'Intocables' AS Consulta, i.nCuil, i.nOrden, i.sAportes, i.sObservaciones
FROM   Intocables i WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = i.nCuil
ORDER BY i.nCuil, i.nOrden;

-- 5. Salida: es la tabla que lee el Clarion como DgiAA (NAME('dbo.Salida') en aportes.clw)
SELECT 'Salida' AS Consulta, s.nCuil, s.nCuit, s.sPeriodo,
       CASE WHEN EXISTS (SELECT 1 FROM Padron p WITH (NOLOCK) WHERE p.nCuit = s.nCuit AND p.nSucursal = 0) THEN 'S' ELSE 'N' END AS EnPadron,
       CASE WHEN EXISTS (SELECT 1 FROM TitularPadron tp WITH (NOLOCK) WHERE tp.nCuil = s.nCuil AND tp.nCuit = s.nCuit) THEN 'S' ELSE 'N' END AS VinculoExiste
FROM   Salida s WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = s.nCuil
ORDER BY s.nCuil, s.nCuit;

-- 6. Tamaño y rango de períodos de las dos tablas
SELECT 'DgiAA' AS Tabla, COUNT(*) AS Filas, MIN(sPeriodo) AS PeriodoMin, MAX(sPeriodo) AS PeriodoMax FROM DgiAA WITH (NOLOCK)
UNION ALL
SELECT 'Salida', COUNT(*), MIN(sPeriodo), MAX(sPeriodo) FROM Salida WITH (NOLOCK);

-- 7. Errores que grabó el Clarion en la última corrida del 002 (GrabaError)
SELECT 'DGIAAER' AS Consulta, e.*
FROM   DGIAAER e WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = e.nCuil
ORDER BY e.nCuil, e.nCuit;

-- 8. Última modificación del titular
SELECT 'Titular FUM' AS Consulta, t.nCuil, t.nSituacionRevista, t.dFUM, t.sCodSistProceso, t.sCodUsuario
FROM   Titular t WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = t.nCuil
WHERE  t.nOrden = 0;

-- 9. Pagos de monotributo (DgiDB): el CUIL 20043058399 tiene en Salida una fila con CUIL = CUIT
SELECT 'PagosMonotributo' AS Consulta, m.nCuil, MAX(m.sPeriodo) AS UltimoPeriodo, COUNT(*) AS Pagos
FROM   DgiDB.dbo.PagosMonotributo m WITH (NOLOCK)
JOIN   @Cuiles c ON c.nCuil = m.nCuil
GROUP BY m.nCuil;
