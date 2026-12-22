# Proceso 002: afiliados con declaración jurada y sin aportes

Actualización de Aportes · 19/11/2026

## Resumen

- La simulación del **proceso 002 (Actualización de Aportes)** pasa a las afiliadas **27965474124** y **27964765311 de 1 a 20**. Son afiliadas nuevas y no tienen aportes en la tabla que lee el proceso, pero sus empleadores ya presentaron la **declaración jurada (DDJJ) de 10/2026**. La segunda tiene además el aporte de 10/2026, que todavía no está procesado.
- **La causa:** el proceso 002, igual que el programa anterior, **solo mira aportes**, no declaraciones juradas.
- **Propuesta:** que una DDJJ reciente cuente como un aporte para no pasar a nadie a "sin aportes". Hace falta la confirmación del área (consulta 1).
- La misma revisión **responde la consulta 4 del informe del 17/11/2026:** la afiliada **27391133196** tiene una DDJJ de 10/2026 de otro empleador. Con la propuesta, quedaría en 1.
- **Aparece una pregunta nueva (consulta 2):** hay **1.290 afiliados en situación 1 con fecha tope vigente**, como esta afiliada nueva. El período de gracia hoy solo protege a la situación 21.
- La aplicación sigue en modo prueba: **simula y no modifica la base**. No se hizo ningún cambio en el proceso a partir de este caso.

## Caso 27965474124

| Dato | Valor |
|---|---|
| Situación | 1, con fecha tope 25/11/2026 |
| Alta en la obra social | 26/10/2026 |
| Empleador principal | 30655143080 |
| Aportes informados por AFIP | Ninguno |
| Declaraciones juradas | **10/2026**, del empleador principal (cargada el 13/11/2026) |

**Qué pasa:** el proceso lee su empleador principal y no encuentra aportes. Como no tiene ningún otro aporte vigente, la **pasa de 1 a 20**.

**Por qué la DDJJ sí indica que trabaja:** el empleador la declaró en su nómina de 10/2026. El aporte de ese mes todavía no llegó, porque AFIP informa los aportes después que las declaraciones juradas. A mediados de noviembre:

| Fuente | Último período con la mayoría de los datos |
|---|---|
| Declaraciones juradas | **10/2026** (121.966 trabajadores declarados) |
| Aportes | **09/2026** |

## Caso 27964765311

| Dato | Valor |
|---|---|
| Situación | 1, con fecha tope 26/11/2026 |
| Alta en la obra social | 27/10/2026 |
| Empleador principal | 30515593914 |
| Aportes en la tabla que lee el 002 | Ninguno |
| Aporte en el detalle de AFIP | **10/2026**, del empleador principal (cargado el 16/11/2026, **todavía sin procesar**) |
| Declaraciones juradas | **10/2026**, del empleador principal (cargada el 13/11/2026) |

**Qué pasa:** igual que en el caso anterior, el proceso no encuentra aportes y la **pasa de 1 a 20**. En este caso el aporte de octubre ya llegó, pero todavía no se procesó en la tabla que lee el 002 (ver informe del 17/11/2026, consulta 3: el 002 tiene que correr después de procesar la carga de AFIP).

## Caso 27391133196 (consulta 4 del informe del 17/11/2026)

En ese informe preguntamos dónde se veían aportes posteriores a 07/2026. No los hay, pero sí hay **declaraciones juradas**:

| Período | Empleador | Qué hay |
|---|---|---|
| 01/2026 a 07/2026 | 30639760347 (principal) | Aporte y DDJJ todos los meses |
| 08/2026 y 09/2026 | — | Nada |
| **10/2026** | **30627326463** | **DDJJ** (cargada el 13/11/2026), sin aporte todavía |

Cambió de empleador: el nuevo, 30627326463, ya la declaró en octubre. **Con la propuesta de la consulta 1, quedaría en 1.**

## Afiliados nuevos en situación 1 con fecha tope

Las dos afiliadas nuevas están en **situación 1 con fecha tope** (25/11/2026 y 26/11/2026), no en 21. En las dos, la fecha tope es un mes después del alta. Hoy hay:

| Situación | Con fecha tope de hoy en adelante |
|---|---|
| 1 | **1.290** titulares |
| 21 (gracia) | 587 titulares |

La corrección del 18/11/2026 hace que un "empleador nuevo" con aporte vencido no pase a 20 a quien está en período de gracia. Pero esa corrección **solo mira la situación 21**, igual que el paso de "sin aportes".

Los dos afiliados nuevos de esa corrección (20402289334 y 20408491410) **hoy figuran en situación 1 con fecha tope** (15/11/2026 y 21/11/2026), no en 21. En esa situación, la corrección ya no los cubre.

## Consultas al área

**Consulta 1. La declaración jurada como evidencia de trabajo** (27965474124, 27964765311 y 27391133196)
¿Confirman que, si el afiliado tiene una DDJJ de los últimos 3 meses, el 002 no lo pasa a "sin aportes", aunque todavía no tenga el aporte?
- a. ¿La DDJJ solo **evita que pase a 20**, o también tiene que **devolver a 1** a quien ya está en 20? Proponemos lo primero.
- b. ¿Se dejan afuera las modalidades **027 y 099**, igual que en el proceso de bajas por falta de DDJJ?
- c. ¿Los 3 meses se cuentan igual que para los aportes, desde el mes en curso?

**Consulta 2. Afiliados en situación 1 con fecha tope vigente**
¿Un afiliado en situación 1 con fecha tope de hoy en adelante tiene que tratarse como el período de gracia (situación 21)? Es decir: mientras no venza la fecha tope, el 002 no lo pasa a 20 por falta de aportes. Con esto, 27965474124 y 27964765311 quedarían en 1 aunque no se tomen en cuenta las DDJJ.

## Anexo para Sistemas

- **Consultas de solo lectura:** `docs/casos/002_ddjj_sin_aporte/consultas.sql` y `consultas-27964765311.sql`, ejecutadas el 19/11/2026 contra `sqlfatsa` (AfiliacionesDB y DgiDB). 27964765311 tiene modalidad 014 en `RA`; su aporte de 202610 está en `DgiDB.dbo.Aportes` con `dprocesado` nulo.
- **Fuente de DDJJ:** `DgiDB.dbo.RA` (`nCuil`, `nCuit`, `sPeriodo`, `sModalidad`). Ya la usa BajaPorFaltaDDJJ (`DeteccionService`): último período por CUIL excluyendo `sModalidad` 027 y 099. Modalidades de los casos: 710 (27965474124) y 008 (27391133196).
- **Implementación propuesta (consulta 1):** sumar el último período de `RA` por CUIL, sin las modalidades excluidas, a `UltimoAportePorCuil`. Ese control ya frena "Sin aportes" y "CUIT nuevo" con aporte vencido. No toca el camino "con aportes".
- **Período de gracia (consulta 2):** `ReglasActualizacionAportes.EnPeriodoDeGracia` hoy exige SR 21. Extenderlo a SR 1 con `dFechaTope` vigente es un cambio de una línea, con su test.
- Sin cambios de código a partir de este caso.
