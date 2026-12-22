-- Proceso 002, aportes de ART (20/11/2026). Solo lectura, AfiliacionesDB. Mes en curso 11/2026: vigente desde 202608.
-- 1. Los cinco CUIL del área: titular, vínculos cargados y aportes de AFIP.
SET NOCOUNT ON;
SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'PadronART' ORDER BY ORDINAL_POSITION;
SELECT COUNT(*) AS artEnTabla FROM PadronART;
DECLARE @c TABLE (nCuil decimal(11,0));
INSERT INTO @c VALUES (20230459224),(20276804031),(20309759991),(23222388104),(27303374936);
SELECT CAST(t.nCuil AS bigint) cuil, t.nOrden, t.nSituacionRevista sr, CONVERT(varchar(10), t.dFechaTope, 103) tope, CONVERT(varchar(10), t.dFUM, 103) fum, RTRIM(t.sCodSistProceso) proc_, RTRIM(t.sCodUsuario) usr
FROM Titular t JOIN @c c ON c.nCuil = t.nCuil WHERE t.nOrden = 0 ORDER BY t.nCuil;
SELECT 'TP' src, CAST(tp.nCuil AS bigint) cuil, CAST(tp.nCuit AS bigint) cuit, tp.nSucursal suc, tp.nClase clase, tp.sPrimario prim, tp.sUltAporte ult,
  CASE WHEN EXISTS (SELECT 1 FROM PadronART a WHERE a.nCuit = tp.nCuit) THEN 'ART' ELSE '' END art,
  (SELECT TOP 1 RTRIM(p.sRazonSocial) FROM Padron p WHERE p.nCuit = tp.nCuit AND p.nSucursal = 0) razon
FROM TitularPadron tp JOIN @c c ON c.nCuil = tp.nCuil ORDER BY tp.nCuil, tp.nCuit, tp.nSucursal;
SELECT 'DGI' src, CAST(d.nCuil AS bigint) cuil, CAST(d.nCuit AS bigint) cuit, d.sPeriodo per,
  CASE WHEN EXISTS (SELECT 1 FROM PadronART a WHERE a.nCuit = d.nCuit) THEN 'ART' ELSE '' END art,
  CASE WHEN EXISTS (SELECT 1 FROM Padron p WHERE p.nCuit = d.nCuit AND p.nSucursal = 0) THEN 'enPadron' ELSE '' END padron,
  CASE WHEN EXISTS (SELECT 1 FROM TitularPadron tp WHERE tp.nCuil = d.nCuil AND tp.nCuit = d.nCuit) THEN 'cargado' ELSE '' END tp,
  (SELECT TOP 1 RTRIM(p.sRazonSocial) FROM Padron p WHERE p.nCuit = d.nCuit AND p.nSucursal = 0) razon
FROM DgiAA d JOIN @c c ON c.nCuil = d.nCuil ORDER BY d.nCuil, d.nCuit;

-- 2. Afiliados con aporte de ART vigente: efecto en el 002.
SET NOCOUNT ON;
SELECT COUNT(*) AS artSinPadron FROM PadronART a WHERE NOT EXISTS (SELECT 1 FROM Padron p WHERE p.nCuit = a.nCuit AND p.nSucursal = 0);
WITH artv AS (
  SELECT DISTINCT d.nCuil FROM DgiAA d
  WHERE d.nCuit IN (SELECT nCuit FROM PadronART) AND d.sPeriodo >= '202608' AND d.nCuil <> d.nCuit
), x AS (
  SELECT a.nCuil, ti.nSituacionRevista sr,
    CASE WHEN EXISTS (SELECT 1 FROM DgiAA d2 WHERE d2.nCuil = a.nCuil AND d2.nCuil <> d2.nCuit
                        AND d2.nCuit NOT IN (SELECT nCuit FROM PadronART) AND d2.sPeriodo >= '202608') THEN 1 ELSE 0 END AS otroVigente,
    pr.nCuit prCuit, pr.nClase prClase
  FROM artv a
  JOIN Titular ti ON ti.nCuil = a.nCuil AND ti.nOrden = 0
  OUTER APPLY (SELECT TOP 1 t.nCuit, t.nClase FROM TitularPadron t WHERE t.nCuil = a.nCuil AND t.sPrimario = '1') pr
)
SELECT otroVigente,
  CASE WHEN sr >= 100 OR sr IN (30,32,50,52) OR prCuit IN (99000000082, 99000000098, 99000000034, 99000000058, 33637617449) THEN 'protegido'
       ELSE 'pasa de ' + CAST(sr AS varchar(5)) + ' a ' + CAST(CASE WHEN prCuit IS NULL THEN 2 WHEN prClase = 11 THEN 61 ELSE 1 END AS varchar(5)) END AS efecto,
  COUNT(*) AS cuiles
FROM x GROUP BY otroVigente,
  CASE WHEN sr >= 100 OR sr IN (30,32,50,52) OR prCuit IN (99000000082, 99000000098, 99000000034, 99000000058, 33637617449) THEN 'protegido'
       ELSE 'pasa de ' + CAST(sr AS varchar(5)) + ' a ' + CAST(CASE WHEN prCuit IS NULL THEN 2 WHEN prClase = 11 THEN 61 ELSE 1 END AS varchar(5)) END
ORDER BY otroVigente, COUNT(*) DESC;

-- 3. Detalle de los que están en 20.
SET NOCOUNT ON;
WITH artv AS (
  SELECT DISTINCT d.nCuil FROM DgiAA d
  WHERE d.nCuit IN (SELECT nCuit FROM PadronART) AND d.sPeriodo >= '202608' AND d.nCuil <> d.nCuit
), x AS (
  SELECT a.nCuil, ti.nSituacionRevista sr,
    CASE WHEN EXISTS (SELECT 1 FROM DgiAA d2 WHERE d2.nCuil = a.nCuil AND d2.nCuil <> d2.nCuit
                        AND d2.nCuit NOT IN (SELECT nCuit FROM PadronART) AND d2.sPeriodo >= '202608') THEN 1 ELSE 0 END AS otroVigente,
    pr.nCuit prCuit, pr.nClase prClase
  FROM artv a
  JOIN Titular ti ON ti.nCuil = a.nCuil AND ti.nOrden = 0
  OUTER APPLY (SELECT TOP 1 t.nCuit, t.nClase FROM TitularPadron t WHERE t.nCuil = a.nCuil AND t.sPrimario = '1') pr
)
SELECT CAST(x.nCuil AS bigint) cuil, x.sr, x.otroVigente,
  (SELECT MAX(d.sPeriodo) FROM DgiAA d WHERE d.nCuil = x.nCuil AND d.nCuit IN (SELECT nCuit FROM PadronART)) perArt,
  (SELECT MAX(d.sPeriodo) FROM DgiAA d WHERE d.nCuil = x.nCuil AND d.nCuil <> d.nCuit AND d.nCuit NOT IN (SELECT nCuit FROM PadronART)) perEmpleador,
  CASE WHEN x.prCuit IS NULL THEN 2 WHEN x.prClase = 11 THEN 61 ELSE 1 END dest
FROM x WHERE x.sr = 20 ORDER BY x.otroVigente, x.nCuil;
