# Proceso 002 · Actualización de Aportes: cómo quedó

Aportes.Web v0.1.3 · 20/11/2026 (reemplaza la versión del 19/11/2026)

Este informe junta en un solo lugar todo lo que se decidió y se cambió en el 002 desde el 15/10/2026. Describe **lo que hace el programa hoy**.

## 1. Para qué sirve

Revisa a todos los afiliados que tienen empleador y se fija si el empleador está aportando. Según eso, decide la situación de revista del titular. Sus familiares acompañan al titular.

Hoy la aplicación **solo simula**: muestra qué haría y no cambia nada en la base.

## 2. Cómo leer este informe

| Expresión | Qué significa |
|---|---|
| **Pasa de X a Y** | La situación del titular cambia de X a Y. Sus familiares también pasan a Y, salvo los indicados en la sección 8 |
| **Queda como está** | **No cambia ninguna situación**: ni la del titular ni la de sus familiares |
| **Aporte vigente** | Un aporte de los últimos 3 meses (sección 3) |
| **Empleador principal** | El vínculo marcado como principal en el padrón del afiliado |

## 3. Cuándo un aporte está vigente

- **Aporte:** el período del aporte más 3 meses tiene que llegar al mes en curso. **En noviembre de 2026 sirve un aporte de 08/2026 en adelante.** Un aporte de 07/2026 ya no está vigente.
- **Pago de monotributo:** tiene que ser del mes anterior o posterior. **En noviembre de 2026 sirve un pago de 10/2026 en adelante.**

Los 3 meses se cuentan desde el mes en curso, no desde el último período que informó AFIP (decisión del 18/11/2026).

## 4. A quién no toca nunca

En estos casos **queda como está**, en cualquier situación del proceso:

| Quién | Desde |
|---|---|
| Quien tiene la afiliación principal en **jubilados** (99000000082), **personal doméstico** (99000000098), **monotributo** (99000000034), **adherentes** (99000000058) o **desempleados** (33637617449) | 06/11/2026 |
| Quien está **dado de baja** (situación 100 o más) | 06/11/2026 |
| Quien está en situación **30, 32, 50 o 52** | 06/11/2026 |
| Quien figura en la tabla de **intocables** | Como el Clarion |

**Provisorios (99000000066) no está en esta lista** (11/11/2026). Por ese CUIT nunca entran aportes: quien tiene ahí su afiliación principal se evalúa como cualquier afiliado.

Además, el proceso **no revisa los vínculos** con esos seis CUIT especiales ni los vínculos con empleadores ART. Esos vínculos no cambian a nadie, pero la persona sí puede cambiar por otro de sus vínculos, salvo que esté en la lista de arriba.

## 5. Los caminos, uno por uno

El proceso compara, para cada afiliado, los empleadores cargados en su padrón con los que informa AFIP. Hay cuatro caminos.

### Camino A · El empleador está en el padrón del afiliado y AFIP informa un aporte vigente

Se aplica cuando el período de AFIP no es más viejo que el último aporte guardado en el padrón.

**A1. Empleador principal**

| Situación que tenía | Resultado |
|---|---|
| 1, 2, 3, 20, 21, 22, 25, 27, 28 o 60 | **Pasa a 1.** Si el empleador es Swiss (clase 11), **pasa a 61** |
| Cualquier otra | Queda como está |

**A2. Empleador no principal, clase 7**

| Situación que tenía | Resultado |
|---|---|
| 25, 27 o 28 | **Pasa a 2** si no tiene fecha de nacimiento cargada (figura 01/01/1900). **Pasa a 3** si la tiene |
| 20, 21 o 22 | **Pasa a 1** |
| 60 | **Pasa a 61** |
| Cualquier otra | Queda como está |

**A3. Empleador no principal, clase 5**

| Situación que tenía | Resultado |
|---|---|
| 2, 3, 20, 21, 25, 27 o 28 | **Pasa a 1** |
| Cualquier otra | Queda como está |

**A4. Empleador no principal de cualquier otra clase:** queda como está, tenga el aporte vigente o vencido.

### Camino B · El empleador está en el padrón del afiliado y no tiene aporte vigente

Se aplica en dos casos:

- AFIP **no informa ningún aporte** de ese empleador para el afiliado, cualquiera sea la clase del vínculo;
- AFIP informa un aporte **vencido**, o más viejo que el guardado en el padrón, y el vínculo es el principal o un no principal de clase 5 o 7.

**Queda como está** si se cumple **cualquiera** de estas condiciones:

1. El vínculo es de clase 1, 2, 3, 4 o 9.
2. El último aporte guardado en el padrón para ese vínculo todavía está vigente.
3. Está en situación **21 con fecha tope** de hoy en adelante (período de gracia).
4. **Aporta por otro empleador:** tiene un aporte vigente de cualquier empleador. No cuentan los aportes de empleadores ART ni los de monotributo (12/11/2026).
5. Está en la lista de la sección 4.

Si no se cumple ninguna:

| Situación que tenía | Resultado |
|---|---|
| 1, 20, 21 o 61 | **Pasa a 20.** Si el empleador de ese vínculo tiene convenio de pagos, **pasa a 22**. Si su empleador principal es Swiss (clase 11), **pasa a 60** (12/11/2026) |
| 2 | **Pasa a 25**, o a 28 con convenio de pagos |
| 3 | **Pasa a 27**, o a 28 con convenio de pagos |
| Cualquier otra | Queda como está |

### Camino C · AFIP informa un empleador que no está en el padrón del afiliado ("empleador nuevo")

**C1. El empleador no está cargado en el padrón de empresas (`Padron`)**

**Regla:** queda como está, y en el registro queda el aviso "No existe el establecimiento".

**Excepción** (como el Clarion, confirmada el 06/11/2026). Se cumple cuando se dan **las tres** condiciones:

- el aporte es de los **últimos 2 meses**: en noviembre de 2026, de **09/2026** en adelante. En este caso, el Clarion compara más estricto que en el resto del proceso y se mantiene igual;
- el afiliado tiene cargado en su padrón **al menos un empleador con número de CUIT mayor** que el del empleador nuevo (ver la consulta 7 de la sección 10);
- no está en la lista de la sección 4.

En ese caso:

| Afiliado | Resultado |
|---|---|
| Con empleador principal | **Pasa a 1**, cualquiera sea la situación que tenía. Si el principal es Swiss (clase 11), **pasa a 61** |
| Sin empleador principal | **Pasa a 2**, cualquiera sea la situación que tenía |

En la excepción no se agrega el vínculo al padrón, porque el empleador no está cargado.

**C2. El empleador sí está cargado en el padrón de empresas**

**Queda como está** si se cumple cualquiera de estas condiciones:

1. La persona **no es titular activo**: el 002 **no da altas** (06/11/2026). Queda el aviso "aporte vigente sin titular activo".
2. Está en la lista de la sección 4.
3. El aporte está vencido y **aporta por otro empleador** (12/11/2026).
4. El aporte está vencido y está en situación **21 con fecha tope** de hoy en adelante (18/11/2026).

Si no se cumple ninguna, **cualquiera sea la situación que tenía**:

| Afiliado | Aporte vigente | Aporte vencido |
|---|---|---|
| Con empleador principal | **Pasa a 1** (61 si el principal es Swiss) | **Pasa a 20** (60 si el principal es Swiss) |
| Sin empleador principal | **Pasa a 2** | **Pasa a 25** |

**Vínculo nuevo:** el listado muestra también el vínculo que se agregaría al padrón del afiliado (no principal, clase 7, con el período de AFIP):

- con aporte vigente, siempre;
- con aporte vencido, solo si el afiliado tiene cargado un empleador con número de CUIT mayor que el nuevo (ver la consulta 7).

### Camino D · AFIP informa un aporte de monotributo (CUIL igual a CUIT)

| Condición | Resultado |
|---|---|
| Está en situación 1, 2 o 21, tiene pago de monotributo vigente y no está en la lista de la sección 4 | **Pasa a 20**, aunque también aporte por un empleador (como el Clarion) |
| Cualquier otro caso | Queda como está |

## 6. Afiliados con varios empleadores

Cada empleador del afiliado se revisa por separado, en orden de número de CUIT, y cada revisión parte de lo que dejó la anterior. **La situación final es la del último cambio.**

El listado muestra una fila por afiliado:

- **Actual:** la situación antes de correr.
- **Nuevo:** la situación al final.
- **Evaluaciones:** cuántas veces se revisó.

## 7. Diferencias con el programa anterior (Clarion)

| Fecha | Tema | Clarion | Ahora |
|---|---|---|---|
| 15/10/2026 | Vencimiento del último aporte | Lo comparaba como texto y esas bajas nunca se hacían | Se compara como fecha |
| 06/11/2026 | Afiliados protegidos | Solo en el camino B, con 6 CUIT | En todos los caminos, con 5 CUIT, más las situaciones 30, 32, 50, 52 y bajas |
| 06/11/2026 | Monotributo vigente | Último pago más 4 meses | Pago del mes anterior o posterior |
| 06/11/2026 | Altas | Daba altas nuevas y recuperaba bajas | No da ninguna, solo deja el aviso |
| 06/11/2026 | Familiares en 30, 32, 50 y 52 | Los cambiaba si su alta era anterior al 25/09/1998 | No se cambian nunca |
| 11/11/2026 | Provisorios | No lo pasaba a sin aportes | Se evalúa como cualquier afiliado |
| 12/11/2026 | Aporta por otro empleador | Usaba un archivo congelado en 10/2020 | Se calcula con los aportes de AFIP de cada corrida |
| 12/11/2026 | Empleador nuevo con aporte vencido | Pasaba a 20 aunque aportara por otro | Queda como está si aporta por otro |
| 12/11/2026 | Swiss sin aportes | Podía pasar a 20 por un empleador de otra clase | Pasa a 60 si su principal es Swiss |
| 18/11/2026 | Empleador nuevo y período de gracia | Pasaba de 21 a 20 | Queda como está |

## 8. Familiares

Cuando el titular **pasa de X a Y**, sus familiares también pasan a Y, **salvo**:

- los dados de baja (situación 100 o más);
- los que están en 30, 32, 50 o 52.

Esos quedan como están.

Cuando el titular **queda como está**, sus familiares tampoco cambian.

## 9. Qué muestra la última simulación

Simulación del **13/11/2026**, con los cambios hasta el 12/11/2026. **No incluye** la corrección del período de gracia del 18/11/2026.

| Dato | Cantidad |
|---|---|
| Afiliados revisados (filas "Situación titular") | 209.091 |
| **Cambian de situación** | **6.805** |
| Quedan en la misma situación | 202.286 |
| Vínculos nuevos que se agregarían al padrón | 36.668 |
| Altas | 0 |

| Pasa de | A | Afiliados |
|---|---|---|
| 2 | 25 | 2.118 |
| 3 | 27 | 1.721 |
| 1 | 20 | 1.652 |
| 21 | 1 | 452 |
| 3 | 25 | 402 |
| 3 | 2 | 167 |
| 21 | 20 | 155 |
| 61 | 60 | 66 |
| 20 | 25 | 26 |
| 20 | 1 | 21 |
| Otras 14 combinaciones | | 25 |

## 10. Estado de las consultas

### Resueltas

| Fecha | Tema | Respuesta |
|---|---|---|
| 06/11/2026 | Protegidos, monotributo, altas, regla general | Aplicadas (secciones 4 y 5) |
| 11/11/2026 | Provisorios | No es protegido. Aplicado |
| 18/11/2026 | Período de gracia en empleador nuevo | Aplicado (camino C2, condición 4) |
| 18/11/2026 | Ventana de 3 meses | Se cuenta desde el mes en curso. Sin cambios |

### Sin resolver

Para cada consulta se indica **qué hace el 002 mientras no haya respuesta**.

| # | Consulta | Mientras tanto, el 002… |
|---|---|---|
| 1 | **Afiliados que cobran desempleo sin el vínculo de desempleo cargado como principal** (17/11/2026). El 18/11 el área respondió: "por ahora no hagamos nada, lo voy a consultar" | **No está resuelto.** Si no aportan, pasan de 1 a 20 por el camino B |
| 2 | **¿La declaración jurada (DDJJ) reciente cuenta como evidencia de trabajo?** (19/11/2026) | No mira las DDJJ. Un afiliado nuevo con DDJJ pero sin aporte todavía pasa de 1 a 20 |
| 3 | **¿La situación 1 con fecha tope vigente es período de gracia?** (19/11/2026). Hoy hay 1.290 titulares así | Solo protege la situación 21. Los afiliados nuevos en 1 con fecha tope pasan a 20 si todavía no llegó su primer aporte |
| 4 | **¿Quién procesa la carga de aportes de AFIP y cuándo?** (17/11/2026) | Hay que correr el 002 **después** de esa carga. Si no, un aporte recién llegado no se ve |
| 5 | **No pasar a sin aportes a quien aporta por otro empleador, y Swiss decide por su principal** (12/11/2026) | Ya funciona así (camino B, condición 4, y camino B, Swiss pasa a 60). Falta la confirmación |
| 6 | **Empleadores cargados en dos sucursales con distinta clase**, y el caso 20337178570 (12/11/2026) | Lee las sucursales en orden y aplica la clase de cada una |
| 7 | **Nueva. ¿La excepción del camino C1 y el vínculo nuevo con aporte vencido (camino C2) tienen que depender del número de CUIT?** Hoy, como el Clarion, dependen de que el afiliado tenga cargado un empleador con CUIT mayor que el nuevo | Se mantiene como el Clarion. Si el área prefiere que alcance con tener **cualquier** empleador cargado, es un cambio chico |

**Las consultas 1, 2 y 3 son las que más afectan los resultados.**

### Pendientes de Sistemas

- **Publicar la versión 0.1.3 en el entorno de prueba y simular de nuevo.** Incluye la corrección del período de gracia, que todavía no se probó con datos reales.
- **Corrida real:** la aplicación solo simula. Todavía no graba los vínculos nuevos en el padrón. Hay que terminarlo antes de reemplazar al Clarion.
- **Tabla de aportes:** el Clarion lee `Salida` y la aplicación lee `DgiAA`. En los casos revisados tienen los mismos datos, pero falta decidir cuál usar.

## Anexo para Sistemas

- **Código:** `src/Aportes.Aplicacion/Procesos/Proceso002ActualizacionAportes.cs`. Camino A: `CuilesYCuitsIgualesAsync`. Camino B: `SinAportesAsync`. Camino C: `AltaOActSitAsync` y `ActSitRevistaAsync`. Camino D: `MonotributistaEnDgiAsync`. Reglas: `ReglasActualizacionAportes`, `ReglasVigencia`, `UltimoAportePorCuil`, `CuitsEspeciales.Protegidos`, `Sr.EsModificable`.
- **Vigencia estricta en C1:** `vigenteEstricto` compara con `>` (período + 3 meses mayor que el primer día del mes), como el Clarion (`PeriodoDgi6 > Loc:Hoy`); el resto del proceso usa `>=` (`ReglasVigencia.AporteVigente`).
- **Excepción y número de CUIT:** `AltaOActSitAsync` recibe `mismoCuil = true` solo cuando la fila de `TitularPadron` que se está leyendo es del mismo CUIL, es decir, cuando el CUIL tiene un vínculo con CUIT mayor que el de `DgiAA` pendiente de leer. Es el apareo del Clarion (`ComparaCuiles` 322-357 frente a `CuilesIguales` 779-800).
- **Fuente Clarion:** `D:\LAR\App10\Aportes10\aportes002.clw` (`UpAportes`).
- **Tests:** 69 en `tests/Aportes.Dominio.Tests`, todos correctos.
- **Informes parciales:** `docs/casos/002_jubilados_domestica/`, `002_cuit_nuevo_aporte_viejo/`, `002_sr1_a_20_con_aportes/` y `002_ddjj_sin_aporte/`.
- **Números de la sección 9:** contados sobre `docs/Actualización Aportes - simulación 2026-11-13 0745.xlsx`, hoja "Casos".
