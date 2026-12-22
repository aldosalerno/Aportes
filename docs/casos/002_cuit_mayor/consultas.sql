-- Proceso 002, punto 7 (20/11/2026). Solo lectura, AfiliacionesDB. Fechas para el mes en curso 11/2026.
-- Hoja A: empleador no inscripto, aporte vigente estricto (>= 202609).
SET NOCOUNT ON;
WITH tpv AS (
  SELECT t.nCuil, t.nCuit FROM TitularPadron t
  WHERE t.nCuit NOT IN (99000000058, 99000000034, 33637617449, 99000000066, 99000000082, 99000000098)
    AND t.nCuit NOT IN (SELECT nCuit FROM PadronART)
), d AS (
  SELECT a.nCuil, a.nCuit, MAX(a.sPeriodo) AS sPeriodo
  FROM DgiAA a
  WHERE a.nCuil <> a.nCuit
    AND NOT EXISTS (SELECT 1 FROM tpv WHERE tpv.nCuil = a.nCuil AND tpv.nCuit = a.nCuit)
  GROUP BY a.nCuil, a.nCuit
), c AS (
  SELECT d.*
  FROM d
  WHERE NOT EXISTS (SELECT 1 FROM Padron p WHERE p.nCuit = d.nCuit AND p.nSucursal = 0) AND d.sPeriodo >= '202609'
    AND NOT EXISTS (SELECT 1 FROM tpv WHERE tpv.nCuil = d.nCuil AND tpv.nCuit > d.nCuit)
    AND EXISTS (SELECT 1 FROM tpv WHERE tpv.nCuil = d.nCuil)
)
SELECT
  CAST(c.nCuil AS bigint) AS CUIL,
  REPLACE(RTRIM(ti.sApellido) + ', ' + RTRIM(ti.sNombre), '|', '/') AS Afiliado,
  ti.nSituacionRevista AS SR,
  CONVERT(varchar(10), ti.dFechaTope, 103) AS FechaTope,
  CAST(c.nCuit AS bigint) AS CuitNuevo,
  ISNULL((SELECT TOP 1 REPLACE(RTRIM(p.sRazonSocial), '|', '/') FROM Padron p WHERE p.nCuit = c.nCuit AND p.nSucursal = 0), '') AS RazonSocial,
  c.sPeriodo AS Periodo,
  STUFF((SELECT ', ' + CAST(CAST(t.nCuit AS bigint) AS varchar(11))
           + CASE WHEN t.sPrimario = '1' THEN ' principal' ELSE '' END
           + ' clase ' + CAST(t.nClase AS varchar(5))
         FROM TitularPadron t WHERE t.nCuil = c.nCuil ORDER BY t.nCuit, t.nSucursal FOR XML PATH('')), 1, 2, '') AS Cargados,
  CASE WHEN EXISTS (SELECT 1 FROM DgiAA a2 JOIN tpv ON tpv.nCuil = a2.nCuil AND tpv.nCuit = a2.nCuit
                    WHERE a2.nCuil = c.nCuil AND a2.sPeriodo >= '202608') THEN 'Si' ELSE 'No' END AS AportaPorCargado,
  CASE WHEN ti.nSituacionRevista >= 100 OR ti.nSituacionRevista IN (30, 32, 50, 52) THEN 'situacion ' + CAST(ti.nSituacionRevista AS varchar(5))
       WHEN pr.nCuit IN (99000000082, 99000000098, 99000000034, 99000000058, 33637617449) THEN 'principal ' + CAST(CAST(pr.nCuit AS bigint) AS varchar(11))
       ELSE '' END AS Protegido,
  CASE WHEN pr.nCuit IS NULL THEN 2 WHEN pr.nClase = 11 THEN 61 ELSE 1 END AS Destino
FROM c
JOIN Titular ti ON ti.nCuil = c.nCuil AND ti.nOrden = 0
OUTER APPLY (SELECT TOP 1 t.nCuit, t.nClase FROM TitularPadron t WHERE t.nCuil = c.nCuil AND t.sPrimario = '1') pr
ORDER BY c.nCuil, c.nCuit;

-- Hoja B: empleador inscripto, aporte vencido (< 202608).
WITH tpv AS (
  SELECT t.nCuil, t.nCuit FROM TitularPadron t
  WHERE t.nCuit NOT IN (99000000058, 99000000034, 33637617449, 99000000066, 99000000082, 99000000098)
    AND t.nCuit NOT IN (SELECT nCuit FROM PadronART)
), d AS (
  SELECT a.nCuil, a.nCuit, MAX(a.sPeriodo) AS sPeriodo
  FROM DgiAA a
  WHERE a.nCuil <> a.nCuit
    AND NOT EXISTS (SELECT 1 FROM tpv WHERE tpv.nCuil = a.nCuil AND tpv.nCuit = a.nCuit)
  GROUP BY a.nCuil, a.nCuit
), c AS (
  SELECT d.*
  FROM d
  WHERE EXISTS (SELECT 1 FROM Padron p WHERE p.nCuit = d.nCuit AND p.nSucursal = 0) AND d.sPeriodo < '202608'
    AND NOT EXISTS (SELECT 1 FROM tpv WHERE tpv.nCuil = d.nCuil AND tpv.nCuit > d.nCuit)
    AND EXISTS (SELECT 1 FROM tpv WHERE tpv.nCuil = d.nCuil)
)
SELECT
  CAST(c.nCuil AS bigint) AS CUIL,
  REPLACE(RTRIM(ti.sApellido) + ', ' + RTRIM(ti.sNombre), '|', '/') AS Afiliado,
  ti.nSituacionRevista AS SR,
  CONVERT(varchar(10), ti.dFechaTope, 103) AS FechaTope,
  CAST(c.nCuit AS bigint) AS CuitNuevo,
  ISNULL((SELECT TOP 1 REPLACE(RTRIM(p.sRazonSocial), '|', '/') FROM Padron p WHERE p.nCuit = c.nCuit AND p.nSucursal = 0), '') AS RazonSocial,
  c.sPeriodo AS Periodo,
  STUFF((SELECT ', ' + CAST(CAST(t.nCuit AS bigint) AS varchar(11))
           + CASE WHEN t.sPrimario = '1' THEN ' principal' ELSE '' END
           + ' clase ' + CAST(t.nClase AS varchar(5))
         FROM TitularPadron t WHERE t.nCuil = c.nCuil ORDER BY t.nCuit, t.nSucursal FOR XML PATH('')), 1, 2, '') AS Cargados,
  CASE WHEN EXISTS (SELECT 1 FROM DgiAA a2 JOIN tpv ON tpv.nCuil = a2.nCuil AND tpv.nCuit = a2.nCuit
                    WHERE a2.nCuil = c.nCuil AND a2.sPeriodo >= '202608') THEN 'Si' ELSE 'No' END AS AportaPorCargado,
  CASE WHEN ti.nSituacionRevista >= 100 OR ti.nSituacionRevista IN (30, 32, 50, 52) THEN 'situacion ' + CAST(ti.nSituacionRevista AS varchar(5))
       WHEN pr.nCuit IN (99000000082, 99000000098, 99000000034, 99000000058, 33637617449) THEN 'principal ' + CAST(CAST(pr.nCuit AS bigint) AS varchar(11))
       ELSE '' END AS Protegido,
  CASE WHEN pr.nCuit IS NULL THEN 2 WHEN pr.nClase = 11 THEN 61 ELSE 1 END AS Destino
FROM c
JOIN Titular ti ON ti.nCuil = c.nCuil AND ti.nOrden = 0
OUTER APPLY (SELECT TOP 1 t.nCuit, t.nClase FROM TitularPadron t WHERE t.nCuil = c.nCuil AND t.sPrimario = '1') pr
ORDER BY c.nCuil, c.nCuit;
