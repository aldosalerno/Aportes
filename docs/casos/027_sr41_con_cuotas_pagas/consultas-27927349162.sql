-- Proceso 027 (monotributistas). CUIL 27927349162 quedó en SR 41 con todas las cuotas pagas (16/12/2026).
-- Solo lectura. Correr en SSMS contra sqlfatsa, todo junto (F5). Pegar las 8 grillas de resultado.
USE AfiliacionesDB;
SET NOCOUNT ON;
DECLARE @cuil decimal(11,0) = 27927349162;

-- 1. Titular: situación actual y qué proceso la tocó por última vez.
SELECT CAST(t.nCuil AS bigint) cuil, t.nOrden, t.nSituacionRevista sr,
       CONVERT(varchar(19), t.dFUM, 120) fum, RTRIM(t.sCodSistProceso) proceso, RTRIM(t.sCodUsuario) usuario,
       CONVERT(varchar(10), t.dFechaTope, 103) tope
FROM Titular t WHERE t.nCuil = @cuil AND t.nOrden = 0;

-- 2. Vínculos: el 027 toma el de CUIT 99000000034 con sPrimario = '1' y cuenta desde su fecha de ingreso.
SELECT CAST(tp.nCuit AS bigint) cuit, tp.nSucursal suc, tp.nClase clase, '[' + tp.sPrimario + ']' prim,
       CONVERT(varchar(10), tp.dFechaIngreso, 103) ingreso, tp.sUltAporte ult
FROM TitularPadron tp WHERE tp.nCuil = @cuil ORDER BY tp.sPrimario DESC, tp.nCuit;

-- 3. Intocables: si figura con sAportes = 'S', el 027 no lo toca.
SELECT * FROM Intocables WHERE nCuil = @cuil;

-- 4. Pagos de monotributo, tal cual están (los corchetes muestran espacios de más).
SELECT '[' + p.sPeriodo + ']' periodo, '[' + p.sEstado + ']' estado
FROM DgiDB.dbo.PagosMonotributo p WHERE p.nCuil = @cuil ORDER BY p.sPeriodo;

-- 5. Meses sin pago entre el ingreso y el corte (con las dos reglas: hoy-30 y mes anterior).
DECLARE @ingreso datetime = (SELECT TOP 1 tp.dFechaIngreso FROM TitularPadron tp
                             WHERE tp.nCuil = @cuil AND tp.nCuit = 99000000034 AND tp.sPrimario = '1');
DECLARE @desde datetime = DATEADD(month, DATEDIFF(month, 0, @ingreso), 0);
DECLARE @corteActual datetime = DATEADD(month, DATEDIFF(month, 0, GETDATE() - 30), 0);
DECLARE @corteNuevo datetime = DATEADD(month, DATEDIFF(month, 0, GETDATE()) - 1, 0);
WITH meses AS (
    SELECT @desde mes
    UNION ALL
    SELECT DATEADD(month, 1, mes) FROM meses WHERE mes < @corteActual OR mes < @corteNuevo
)
SELECT CONVERT(char(6), m.mes, 112) mesSinPago,
       CASE WHEN m.mes <= @corteActual THEN 'si' ELSE 'no' END exigidoHoyMenos30,
       CASE WHEN m.mes <= @corteNuevo  THEN 'si' ELSE 'no' END exigidoMesAnterior
FROM meses m
WHERE NOT EXISTS (SELECT 1 FROM DgiDB.dbo.PagosMonotributo p
                  WHERE p.nCuil = @cuil AND RTRIM(LTRIM(p.sPeriodo)) = CONVERT(char(6), m.mes, 112))
ORDER BY m.mes
OPTION (MAXRECURSION 1000);
SELECT CONVERT(varchar(10), @ingreso, 103) ingreso027,
       CONVERT(char(6), @corteActual, 112) corteHoyMenos30, CONVERT(char(6), @corteNuevo, 112) corteMesAnterior;

-- 6. Último pago y su marca (1 correctos, 2 insuficiente para el grupo, 3 sin aportes).
SELECT TOP 1 '[' + p.sPeriodo + ']' ultimoPeriodo, '[' + p.sEstado + ']' estado
FROM DgiDB.dbo.PagosMonotributo p WHERE p.nCuil = @cuil ORDER BY p.sPeriodo DESC;

-- 7. Aporte SEO (decide los familiares cuando la marca es 2).
SELECT MAX(a.sPeriodo) ultimoSeo, COUNT(*) cantidad
FROM DgiDB.dbo.Aportes a WHERE a.nCuit = @cuil AND a.sConcepto = 'SEO';

-- 8. Familiares.
SELECT * FROM Familiar WHERE nCuil = @cuil ORDER BY nOrden;
