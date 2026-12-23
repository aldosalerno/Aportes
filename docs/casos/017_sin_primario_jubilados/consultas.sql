-- 017 Jubilados: titulares sin vínculo principal con jubilados (CUIT 99000000082)
-- que igual entran en el proceso. Casos: 20066586635 y 20112645420.
-- Solo lectura (SELECT). Correr en SSMS contra el servidor de producción.
-- 22/12/2026

-- 1) Vínculos del titular (todos los empleadores). Mirar:
--    - si hay una fila con nCuit = 99000000082 y sPrimario = '0'  -> tiene vínculo de jubilados, no principal:
--      el proceso solo le actualiza el último aporte (sUltAporte) a ese vínculo;
--    - si NO hay fila con nCuit = 99000000082                     -> el proceso le crearía el vínculo
--      (filial 1, centro 0, clase 5), no principal porque ya tiene otro principal.
SELECT tp.nCuil, tp.nCuit, tp.nSucursal, tp.nFilial, tp.nCentro, tp.nClase,
       tp.sPrimario, tp.sUltAporte, tp.dFechaIngreso, tp.dFUM, tp.sCodUsuario, tp.sCodSistProceso
FROM AfiliacionesDB.dbo.TitularPadron tp
WHERE tp.nCuil IN (20066586635, 20112645420)
ORDER BY tp.nCuil, tp.sPrimario DESC, tp.nCuit;

-- 2) Situación actual del titular (el proceso lo pasa a 1 si cobra cápita, a 20 si la cápita es cero).
SELECT t.nCuil, t.nOrden, t.sApellido, t.sNombre, t.nSituacionRevista, t.dFechaAltaOS, t.dFUM
FROM AfiliacionesDB.dbo.Titular t
WHERE t.nCuil IN (20066586635, 20112645420) AND t.nOrden = 0;

-- 3) En qué períodos vinieron en las cápitas o en judicializados (cargas que hizo el Jubilados.exe).
--    Judicial = 'S' -> vino en el archivo de judicializados; NULL o '' -> vino en el de cápitas.
SELECT j.nCuil, j.sPeriodo, j.nParentesco, j.sApellidoNombre, j.nCapita, j.nFilial, j.Judicial
FROM WebDB.dbo.Jubilados j
WHERE j.nCuil IN (20066586635, 20112645420)
ORDER BY j.nCuil, j.sPeriodo DESC, j.nParentesco;
