# Proceso 002: seis casos marcados en la simulación del 13/11/2026

Actualización de Aportes · 17/11/2026

## Resumen

- Se revisaron los seis afiliados marcados en el Excel de la simulación del **proceso 002 (Actualización de Aportes)** del 13/11/2026. Los seis pasan a situación 20.
- Las causas son **cuatro distintas**:
  - **Un error del proceso:** dos afiliados nuevos en período de gracia pasan a 20 por un empleador de hace años. Hay una corrección propuesta, que espera la confirmación del área.
  - **Un dato que falta en el padrón:** dos afiliadas cobran desempleo, pero no tienen cargado el vínculo de desempleo.
  - **Un aporte que todavía no se había procesado:** una afiliada tiene un aporte de octubre que llegó el mismo día de la simulación.
  - **Una afiliada sin aportes después de julio.**
- La aplicación sigue en modo prueba: **simula y no modifica la base**. No se hizo ningún cambio en el proceso a partir de estos casos.

## Resumen de los seis casos

| CUIL | Situación en la simulación | Causa | Qué hace falta |
|---|---|---|---|
| 20402289334 | Pasa de 21 a 20 | Error del proceso: no respeta el período de gracia | Confirmar la corrección (consulta 1) |
| 20408491410 | Pasa de 21 a 20 | Error del proceso: no respeta el período de gracia | Confirmar la corrección (consulta 1) |
| 27390597032 | Pasa de 1 a 20 | Cobra desempleo y no tiene cargado el vínculo de desempleo | Definir cómo se resuelve (consulta 2) |
| 27392764025 | Pasa de 1 a 20 | Cobra desempleo y no tiene cargado el vínculo de desempleo | Definir cómo se resuelve (consulta 2) |
| 27390956296 | Pasa de 1 a 20 | Su aporte de 10/2026 todavía no estaba procesado | Correr el 002 después de procesar AFIP (consulta 3) |
| 27391133196 | Pasa de 1 a 20 | No tiene aportes después de 07/2026 | Confirmar el dato y la regla (consulta 4) |

## Caso por caso

### 20402289334 y 20408491410: afiliados nuevos en período de gracia

**Qué tienen:** son afiliados nuevos, con alta en octubre de 2026. En la simulación estaban en **situación 21** (sin aportes, en período de gracia), con fecha tope **15/11/2026** y **21/11/2026**. Su empleador principal todavía no tiene aportes informados por AFIP.

**Qué pasa:**

1. El proceso lee su empleador principal, no encuentra aportes y ve que están en período de gracia: **no los toca**. Es correcto.
2. Después lee un **empleador anterior** que informa AFIP y no está cargado en su padrón: 33562369509, con aporte de 04/2018, para el primero, y 33678525419, con aporte de 05/2024, para el segundo.
3. Lo trata como "empleador nuevo" con aporte vencido y los **pasa de 21 a 20**, sin mirar el período de gracia.

**El programa anterior hace lo mismo:** en ese paso tampoco mira la fecha tope.

**Corrección propuesta (consulta 1):** que el paso de "empleador nuevo" respete el período de gracia, igual que el de "sin aportes". Un afiliado en 21 con fecha tope vigente no pasaría a 20 por un empleador anterior.

**Dato a revisar:** hoy la base muestra a los dos en **situación 1**, no en 21, aunque su última modificación registrada sigue siendo de octubre.

### 27390597032 y 27392764025: cobran desempleo, pero no tienen el vínculo de desempleo

**Qué tienen:**

| CUIL | Empleador principal | Último aporte | Cápitas de desempleo |
|---|---|---|---|
| 27390597032 | 30576864570 | 01/2026 | De 05/2026 a 11/2026 |
| 27392764025 | 30708288655 | 06/2026 | De 10/2026 a 11/2026 |

Las dos cobran desempleo, pero su afiliación principal sigue siendo el empleador anterior. **No tienen cargado el vínculo de desempleo** (33637617449).

**Qué pasa:**

- El 002 ve que su empleador principal no aporta desde hace más de 3 meses y las **pasa de 1 a 20**.
- El proceso de Desempleados (025) no las revisa, porque solo trabaja con quienes tienen como afiliación principal el vínculo de desempleo.

**El proceso aplica bien la regla con los datos que tiene. La falla está en el dato del padrón.** Hay dos formas de resolverlo (consulta 2):

- **A.** Cargar el vínculo de desempleo como afiliación principal. Con eso, el 002 las protege (desempleados es una afiliación protegida desde el 06/11/2026) y el 025 las administra.
- **B.** Que el 002 también mire las cápitas de desempleo y no toque a quien cobra desempleo en el último período, aunque no tenga el vínculo cargado.

### 27390956296: aporte de octubre todavía sin procesar

**Qué tiene:** su último aporte en la tabla que lee el 002 es de **07/2026**, de otro empleador. En el detalle de AFIP figura además un aporte de **10/2026** de su empleador principal (30546128403). Se cobró el 11/11/2026, se cargó el **13/11/2026** y **todavía no estaba procesado** cuando corrió la simulación (13/11/2026, 07:45).

**Qué pasa:** sin ese aporte, el proceso la ve sin aportes en los últimos 3 meses y la **pasa de 1 a 20**. Cuando se procese, el aporte va a quedar vigente y no va a pasar a 20.

**Qué hace falta (consulta 3):** correr el 002 después de procesar la última carga de AFIP.

### 27391133196: sin aportes después de julio

**Qué tiene:** aportó todos los meses de 01/2026 a 07/2026 por su empleador principal (30639760347). Después no hay aportes: ni 08, ni 09, ni 10. Se revisaron las tres fuentes de aportes y en las tres el último es de 07/2026.

**Qué pasa:** la regla del 002 pide un aporte de los últimos 3 meses. En noviembre hace falta uno de 08/2026 o posterior, así que la **pasa de 1 a 20**.

**Sobre la regla (consulta 4):** hoy los 3 meses se cuentan desde el mes en curso, como en el programa anterior. Pero AFIP informa con atraso: a mediados de noviembre, el último período con la mayoría de los aportes es **09/2026**. Si los 3 meses se contaran desde el último período informado por AFIP, esta afiliada (último aporte 07/2026) **quedaría en 1**.

## Consultas al área

**Consulta 1. Período de gracia y empleador nuevo** (20402289334 y 20408491410)
¿Confirman que un afiliado en situación 21 con fecha tope vigente no tiene que pasar a 20 por un empleador anterior con aporte vencido? Además: hoy la base muestra a los dos en situación 1. ¿Se los cambió a mano después del 13/11?

**Consulta 2. Afiliados que cobran desempleo sin el vínculo cargado** (27390597032 y 27392764025)
¿Cuál de las dos formas corresponde?
- A. Cargar el vínculo de desempleo como afiliación principal. ¿Quién lo hace?
- B. Que el 002 no toque a quien tiene cápita de desempleo en el último período.

**Consulta 3. Cuándo correr el 002** (27390956296)
¿Quién procesa la carga de aportes de AFIP y cuándo? El 002 tiene que correr después de ese proceso.

**Consulta 4. Afiliada 27391133196 y la ventana de 3 meses**
- ¿Dónde ven aportes posteriores a 07/2026? En lo que llegó de AFIP no hay ninguno.
- ¿Los 3 meses se cuentan desde el mes en curso, como hoy, o desde el último período informado por AFIP?

## Anexo para Sistemas

- **Simulación revisada:** `docs/Actualización Aportes - simulación 2026-11-13 0745.xlsx`, con la versión que incluye los cambios del 12/11/2026 (último aporte por CUIL calculado desde `DgiAA`).
- **Consultas de solo lectura**, ejecutadas el 17/11/2026 contra `sqlfatsa`: `consultas.sql` (27390956296 y 27391133196) y `consultas-otros-4.sql` (los otros cuatro). Bases: AfiliacionesDB, DgiDB y WebDB.
- **Período de gracia:** `SinAportesAsync` omite SR 21 con `dFechaTope` vigente. `AltaOActSitAsync`/`ActSitRevistaAsync` (CUIT nuevo) no lo controla, igual que el Clarion (`ActSitRevista`, `aportes002.clw` 807-874). En los dos casos el CUIT nuevo se lee con `mismoCuil = false`: el CUIT de DGI es mayor que el último vínculo del padrón.
- **Desempleo:** las cápitas están en `WebDB.dbo.Capitas` (último período 202611). El 025 recorre solo `TitularPadron` con `nCuit = 33637617449` y `sPrimario = '1'`.
- **Aporte sin procesar:** `DgiDB.dbo.Aportes`, fila de 202610 con `dFechaCarga` 13/11/2026 y `dprocesado` nulo. `DgiAA` llega hasta 202609 en la mayoría de los vínculos (123.593) y hasta 202610 en 8.709.
- **Hallazgo para el 029:** `DgiDB.dbo.Aportes` tiene `nCuil` (trabajador) y `nCuit` (empleador). El 029 busca con `WHERE nCuit = <CUIL>`. Se revisará con el caso pendiente 27961010700.
- Sin cambios de código a partir de estos casos.
