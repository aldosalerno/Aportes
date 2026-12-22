-- 002 Actualización de Aportes: SR 2 y 3 que pasan a 1 (14/12/2026).
-- SOLO LECTURA: únicamente SELECT. Correr en SSMS conectado a SQLFATSA.
-- CUIL de ejemplo que pasó el área: 20206980029 y 20243935084.
-- Aportes vigentes al 14/12/2026: período 202609 o posterior (período + 3 meses alcanza diciembre).

USE AfiliacionesDB;

-- 1. Titular (nOrden = 0): SR y fecha tope actuales.
SELECT t.nCuil, t.nOrden, t.nSituacionRevista, t.dFechaTope
FROM   AfiliacionesDB.dbo.Titular t
WHERE  t.nCuil IN (20206980029, 20243935084)
ORDER  BY t.nCuil, t.nOrden;

-- 2. Familiares: SR y fecha tope actuales.
SELECT f.nCuil, f.nOrden, f.nSituacionRevista, f.dFechaTope
FROM   AfiliacionesDB.dbo.Familiar f
WHERE  f.nCuil IN (20206980029, 20243935084)
ORDER  BY f.nCuil, f.nOrden;

-- 3. Empleadores (vínculos), con marca de principal, clase y si el CUIT está en el padrón.
SELECT tp.nCuil, tp.nCUIT, tp.nSucursal, tp.nClase, tp.sPrimario,
       CASE WHEN EXISTS (SELECT 1 FROM AfiliacionesDB.dbo.Padron p WHERE p.nCUIT = tp.nCUIT) THEN 'SI' ELSE 'NO' END AS EnPadron,
       CASE WHEN EXISTS (SELECT 1 FROM AfiliacionesDB.dbo.PadronART a WHERE a.nCuit = tp.nCUIT) THEN 'SI' ELSE 'NO' END AS EsArt
FROM   AfiliacionesDB.dbo.TitularPadron tp
WHERE  tp.nCuil IN (20206980029, 20243935084)
ORDER  BY tp.nCuil, tp.sPrimario DESC, tp.nCUIT;

-- 4. Aportes en Salida desde 202609, por CUIT (el último período de cada uno).
SELECT s.nCuil, s.nCUIT, MAX(s.sPeriodo) AS UltimoPeriodo,
       CASE WHEN EXISTS (SELECT 1 FROM AfiliacionesDB.dbo.PadronART a WHERE a.nCuit = s.nCUIT) THEN 'SI' ELSE 'NO' END AS EsArt,
       CASE WHEN EXISTS (SELECT 1 FROM AfiliacionesDB.dbo.Padron p WHERE p.nCUIT = s.nCUIT) THEN 'SI' ELSE 'NO' END AS EnPadron
FROM   AfiliacionesDB.dbo.Salida s
WHERE  s.nCuil IN (20206980029, 20243935084)
  AND  s.sPeriodo >= '202609'
GROUP  BY s.nCuil, s.nCUIT
ORDER  BY s.nCuil, UltimoPeriodo DESC;

-- 5. Domésticas: pares CUIL/CUIT con concepto O02 desde 202609.
SELECT DISTINCT d.nCuil, d.nCuit
FROM   DgiDB.dbo.Aportes d
WHERE  d.nCuil IN (20206980029, 20243935084)
  AND  d.sConcepto = 'O02'
  AND  d.sPeriodo >= '202609';

-- 6. Intocables.
SELECT i.nCuil
FROM   AfiliacionesDB.dbo.Intocables i
WHERE  i.nCuil IN (20206980029, 20243935084);
