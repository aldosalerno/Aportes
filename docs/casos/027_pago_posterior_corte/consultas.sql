-- Proceso 027 (Monotributo; "Proceso 2" para el área). Hallazgo 6.3: un pago más nuevo que el mes de corte
-- puede sacar la cobertura. Respuesta del área: tomar el último pago DENTRO del mes de corte.
-- CUIL 27273230071 y 27169962559 (consulta del 17/12/2026).
-- Solo lectura. Correr en SSMS contra sqlfatsa, todo junto (F5). Pegar las 5 grillas de resultado.
USE AfiliacionesDB;
SET NOCOUNT ON;

DECLARE @c1 decimal(11,0) = 27273230071;
DECLARE @c2 decimal(11,0) = 27169962559;
-- Corte de hoy (hoy menos 30 días) y corte decidido por el área (mes anterior). En diciembre de 2026 dan igual.
DECLARE @corteHoyMenos30 char(6) = CONVERT(char(6), GETDATE() - 30, 112);
DECLARE @corteMesAnterior char(6) = CONVERT(char(6), DATEADD(month, -1, GETDATE()), 112);
DECLARE @corte char(6) = @corteHoyMenos30;

-- 1. Titular: situación actual y qué proceso la tocó por última vez.
SELECT CAST(t.nCuil AS bigint) cuil, t.nSituacionRevista sr,
       CONVERT(varchar(19), t.dFUM, 120) fum, RTRIM(t.sCodSistProceso) proceso, RTRIM(t.sCodUsuario) usuario,
       CONVERT(varchar(10), t.dFechaTope, 103) tope
FROM Titular t WHERE t.nCuil IN (@c1, @c2) AND t.nOrden = 0 ORDER BY t.nCuil;

-- 2. Vínculos: el 027 solo mira el de CUIT 99000000034 con sPrimario = '1' y cuenta desde su fecha de ingreso.
SELECT CAST(tp.nCuil AS bigint) cuil, CAST(tp.nCuit AS bigint) cuit, tp.nSucursal suc, tp.nClase clase,
       '[' + tp.sPrimario + ']' prim, CONVERT(varchar(10), tp.dFechaIngreso, 103) ingreso, tp.sUltAporte ult
FROM TitularPadron tp WHERE tp.nCuil IN (@c1, @c2) ORDER BY tp.nCuil, tp.sPrimario DESC, tp.nCuit;

-- 3. Intocables: si figura con sAportes = 'S', el 027 no lo toca.
SELECT * FROM Intocables WHERE nCuil IN (@c1, @c2);

-- 4. Pagos de monotributo (marca: 1 correctos, 2 insuficiente para el grupo, 3 sin aportes).
SELECT CAST(p.nCuil AS bigint) cuil, '[' + p.sPeriodo + ']' periodo, '[' + p.sEstado + ']' marca,
       CASE WHEN RTRIM(LTRIM(p.sPeriodo)) > @corte THEN 'POSTERIOR AL CORTE' ELSE '' END obs
FROM DgiDB.dbo.PagosMonotributo p WHERE p.nCuil IN (@c1, @c2) ORDER BY p.nCuil, p.sPeriodo;

-- 5. Resumen: qué hace el 027 hoy y qué haría con la respuesta 6.3.
--    "40" con marca 2 y sin aporte SEO: el titular queda en 40 y los familiares en 41.
WITH c AS (
    SELECT @c1 nCuil UNION ALL SELECT @c2
), v AS (
    SELECT tp.nCuil, MIN(tp.dFechaIngreso) ingreso
    FROM TitularPadron tp
    WHERE tp.nCuil IN (@c1, @c2) AND tp.nCuit = 99000000034 AND tp.sPrimario = '1'
    GROUP BY tp.nCuil
), meses AS (
    SELECT x.nCuil, x.mes FROM (
        SELECT v.nCuil,
               CASE WHEN v.ingreso IS NULL THEN CONVERT(datetime, @corte + '01', 112)
                    ELSE DATEADD(month, DATEDIFF(month, 0, v.ingreso), 0) END mes
        FROM v) x
    WHERE CONVERT(char(6), x.mes, 112) <= @corte
    UNION ALL
    SELECT m.nCuil, DATEADD(month, 1, m.mes) FROM meses m
    WHERE CONVERT(char(6), DATEADD(month, 1, m.mes), 112) <= @corte
), p AS (
    SELECT nCuil, RTRIM(LTRIM(sPeriodo)) periodo, RTRIM(LTRIM(sEstado)) marca
    FROM DgiDB.dbo.PagosMonotributo WHERE nCuil IN (@c1, @c2)
), r AS (
    SELECT c.nCuil,
           CASE WHEN v.nCuil IS NULL THEN 'no' ELSE 'si' END enUniverso027,
           v.ingreso,
           (SELECT COUNT(*) FROM meses m WHERE m.nCuil = c.nCuil
              AND NOT EXISTS (SELECT 1 FROM p WHERE p.nCuil = m.nCuil AND p.periodo = CONVERT(char(6), m.mes, 112))) mesesSinPago,
           (SELECT COUNT(*) FROM p WHERE p.nCuil = c.nCuil) pagos,
           u.periodo ultimoPago, u.marca marcaUltimo,
           uc.periodo ultimoHastaCorte, uc.marca marcaHastaCorte
    FROM c
    LEFT JOIN v ON v.nCuil = c.nCuil
    OUTER APPLY (SELECT TOP 1 periodo, marca FROM p WHERE p.nCuil = c.nCuil ORDER BY periodo DESC) u
    OUTER APPLY (SELECT TOP 1 periodo, marca FROM p WHERE p.nCuil = c.nCuil AND p.periodo <= @corte ORDER BY periodo DESC) uc
)
SELECT CAST(r.nCuil AS bigint) cuil, r.enUniverso027, CONVERT(varchar(10), r.ingreso, 103) ingreso,
       @corte corte, @corteMesAnterior corteMesAnterior, r.mesesSinPago, r.pagos,
       r.ultimoPago, r.marcaUltimo, r.ultimoHastaCorte, r.marcaHastaCorte,
       CASE WHEN r.enUniverso027 = 'no' THEN 'no lo mira'
            WHEN r.mesesSinPago > 0 OR r.pagos = 0 OR r.marcaUltimo = '3' THEN '41'
            WHEN r.marcaUltimo IN ('1', '2') THEN '40'
            ELSE 'no lo toca (marca desconocida)' END hoy,
       CASE WHEN r.enUniverso027 = 'no' THEN 'no lo mira'
            WHEN r.mesesSinPago > 0 OR r.pagos = 0 OR r.marcaHastaCorte = '3' THEN '41'
            WHEN r.marcaHastaCorte IN ('1', '2') THEN '40'
            WHEN r.ultimoHastaCorte IS NULL THEN 'sin pago dentro del corte'
            ELSE 'no lo toca (marca desconocida)' END con63
FROM r ORDER BY r.nCuil
OPTION (MAXRECURSION 1000);
