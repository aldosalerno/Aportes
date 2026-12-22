# Casos revisados del proceso 002: jubilados y personal doméstico

Actualización de Aportes · 03/11/2026

## Resumen

Se revisaron tres CUIL que la simulación web del **proceso 002 (Actualización de Aportes)** modificaba sin que correspondiera.

- **Dos eran errores de la aplicación web** (20043058399 y 27961010700). Ya están corregidos: ahora no se tocan, igual que en el Clarion.
- **Uno lo modifica también el programa Clarion** (20041821141): pasa de 1 a 20. **Hace falta una decisión.**
- **Por qué en el Clarion no se ve:** el proceso 002 del Clarion no recorre el padrón desde noviembre de 2020 (ver el informe *Archivos ur.tps y UltApo.tps del proceso 002*). Si se normaliza esa corrida, el Clarion también pasaría a este jubilado de 1 a 20.

Además, la simulación ahora muestra **cómo quedaría cada afiliado al terminar una corrida real**.

## Casos revisados

| CUIL | Situación hoy | Qué hacía la simulación | Qué hace ahora | Qué haría el Clarion |
|---|---|---|---|---|
| 20043058399 (jubilado) | 1 | Pasa de 1 a 20 | No se modifica | No se modifica |
| 27961010700 (personal doméstico) | 44 | Pasa de 44 a 2 | No se modifica | No se modifica |
| 20041821141 (jubilado) | 1 | Pasa de 1 a 25 | Pasa de 1 a 20 | Pasa de 1 a 20 |

## Caso por caso

### 20043058399: jubilado (corregido)

**Qué tiene:** su afiliación principal es la de jubilados (CUIT 99000000082). Hace años fue autónomo o monotributista: su último pago de monotributo es de **09/2010**.

**Qué pasaba:** la aplicación web tenía invertida la condición de monotributo. Pasaba a situación 20 a quien **no** tenía pago de monotributo vigente, y este jubilado caía en esa condición.

**Cómo funciona el Clarion, y ahora la web:** solo se pasa a situación 20 a quien tiene el pago de monotributo **vigente** (último pago más 4 meses). Con un pago de 2010 no se lo toca.

### 27961010700: personal doméstico (corregido)

**Qué tiene:** su afiliación principal es la de personal doméstico (CUIT 99000000098). AFIP informa aportes de **09/2026** por dos empleadores particulares: 20353311116 y 23280342084. **Ninguno de los dos está cargado en el padrón de empleadores.**

**Qué pasaba:** la aplicación web veía "aporta por un empleador nuevo" y la pasaba a situación 2. No se fijaba si el empleador estaba cargado ni si la persona ya tenía una afiliación principal.

**Cómo funciona el Clarion, y ahora la web:** si el empleador no está cargado en el padrón, no se modifica al afiliado. Solo queda el aviso "No existe el establecimiento".

**Dato a confirmar:** la consulta pedía revisar a esta afiliada en situación 45, pero hoy la base la muestra en **44**, con fecha tope 01/12/2026. Su última modificación es del 02/10/2026.

### 20041821141: jubilado (requiere decisión)

**Qué tiene:** su afiliación principal es la de jubilados (CUIT 99000000082). AFIP tiene registrado un aporte de **10/2002** por el empleador 30557794855, que **sí está cargado** en el padrón de empleadores. Ese vínculo no figura en su padrón.

**Qué hace el Clarion según su programa:** lo trata como "aporte por un empleador nuevo". Como tiene afiliación principal y el aporte está vencido, **pasa de 1 a 20**. La aplicación web hoy hace exactamente lo mismo.

**Por qué no se ve en producción:** el 002 del Clarion no recorre el padrón desde 11/2020, así que hoy no le llega a este afiliado.

**Un dato llamativo:** este afiliado y el 20043058399 fueron modificados **hoy, 03/11/2026, a las 10:28**, desde el sistema de afiliaciones (usuarios `leonardoa` y `luis`). Conviene saber si fue una corrección manual.

**Opciones:**

| Opción | Qué pasa | A favor | En contra |
|---|---|---|---|
| **A. Igual que el Clarion** | Pasa de 1 a 20 | Se respeta el programa original tal cual | Un jubilado queda sin cobertura por un aporte de hace más de 20 años |
| **B. Proteger las afiliaciones principales especiales** | No se modifica | Mismo criterio que el 002 ya aplica cuando alguien deja de aportar | Es un cambio respecto del Clarion. Alcanza a jubilados, personal doméstico, monotributistas, adherentes, desempleados y provisorios |

**Recomendación:** opción **B**, salvo que se defina que estos casos deben pasar a 20.

## Otros cambios en la simulación del 002

1. **Empleador nuevo:** se tiene en cuenta si el afiliado ya tiene una afiliación principal, como hace el Clarion. Con afiliación principal queda en 1 si el aporte está vigente y en 20 si no. Sin afiliación principal, queda en 2 o en 25.
2. **Empleador no cargado:** si el empleador no está en el padrón, no se modifica al afiliado y queda el aviso en el listado.
3. **Altas de titulares:** se hacen como en el Clarion.
   - Si el documento ya está usado por otra persona, no se da el alta y queda como error.
   - Si la persona estuvo afiliada antes, como titular o como familiar, se recuperan sus datos (situación 3 o 27).
   - Si es nueva, se la da de alta en situación 2 o 25.
4. **Monotributo:** se corrigió la condición invertida que se explicó en el caso 20043058399.
5. **El listado muestra el resultado final:**
   - Si un afiliado se evalúa varias veces en la corrida (por ejemplo, por tener varios empleadores), cada evaluación parte de lo que dejó la anterior, como en la corrida real.
   - La fila muestra la situación de antes de correr y la situación final.
   - Se listan también los vínculos nuevos con empleadores y la fecha tope de las altas.

## Preguntas pendientes

| # | Pregunta | Para qué |
|---|---|---|
| 1 | ¿Opción A o B para el caso 20041821141? | Definir cómo trata la web a los afiliados con afiliación principal especial y un empleador nuevo. |
| 2 | ¿Las modificaciones de hoy a las 10:28 de 20041821141 y 20043058399 fueron correcciones manuales? | Saber si estos casos ya se vienen corrigiendo a mano. |
| 3 | ¿La afiliada 27961010700 tenía que estar en 45 o en 44? | Confirmar que el dato de la consulta coincide con la base. |
| 4 | Correr una nueva simulación del 002 y revisar estos tres CUIL. | Verificar los cambios con la corrida completa. |

## Anexo técnico

**Fuentes Clarion:** `D:\LAR\App10\Aportes10\aportes002.clw` (`UpAportes`), `aportes.clw` (diccionario) y `aport036.clw` (`EsMonotributista`).

**Consultas de solo lectura:** `docs/casos/002_jubilados_domestica/consultas.sql`, ejecutadas el 03/11/2026 contra `sqlfatsa` (AfiliacionesDB y DgiDB). `DGIAAER` no tiene filas de estos CUIL e `Intocables` tampoco.

**Hallazgos en el código Clarion:**

- **`ActSitRevista` (807-874):** busca el primario del CUIL (`sPrimario = '1'`, cualquier CUIT). Con primario: 1 o 61 si el aporte está vigente, 20 o 60 si no. Sin primario: 2 o 25. No excluye los CUIT especiales; solo `SinAportes` (1191-1205) lo hace.
- **Control de `Padron` (sucursal 0):**
  - Fila del padrón de otro CUIL (322-357): sin establecimiento no hace nada y graba "2. No existe el establecimiento".
  - CUIT nuevo del mismo CUIL (779-795): sin establecimiento, solo `ActSitRevista` si `PeriodoDgi6 > Loc:Hoy` (estricto) y graba "1. No existe…".
- **`EsMonotributista` (aport036):** verdadero si el último `PagosMonotributo.sPeriodo` + 4 meses es mayor o igual que el mes actual. El 002 pasa a 20 solo en ese caso, con SR 1, 2 o 21.
- **`AltaTitular` (875-1150):**
  - Documento en `AfiSituacion` con SR menor a 100: error.
  - CUIL en `AfiSituacion`: levanta de `TitularB` (SR 3 o 27).
  - Documento con SR 100 de un familiar dado de baja: levanta de `FamiliarB` (SR 3 o 27).
  - Ninguno de los dos: alta nueva (SR 2 o 25).
  - Compara `PeriodoDgi6 > Today()`.
- **`GrabaTitularPadron` (1371-1402):** vínculo nuevo en `TpTemp` (no primario, clase 7, `sUltAporte` el período de DGI). Entra a `TitularPadron` al terminar la corrida.
- **Tabla de entrada:** el archivo `DgiAA` del Clarion apunta a `dbo.Salida`; `dbo.DGIAA` es el archivo `DGICompleto`. La web lee `DgiAA`. Hoy las dos tablas son iguales: 1.667.066 filas, períodos de 199407 a 202612.

**Cambios en la web** (`src/Aportes.Aplicacion/Procesos/Proceso002ActualizacionAportes.cs`, salvo donde se indica):

- `ActSitRevistaAsync`: primario y clase con `ClasePrimarioAsync`.
- `AltaOActSitAsync`: control de `Padron`, y el parámetro `mismoCuil` para distinguir los dos caminos del Clarion.
- `AltaTitularAsync`: replica `AltaTitular`.
- `MonotributistaEnDgiAsync`: condición corregida.
- `TitularesEnCorrida`: estado de los titulares en memoria durante la corrida.
- `VinculoNuevo`: fila "Vínculo TitularPadron" en el listado.
- `ResultadoProceso.Caso` (`src/Aportes.Dominio/IProcesoAportes.cs`): conserva el valor actual del primer caso y toma el nuevo valor y el motivo del último. Vale para todos los procesos.
- También se actualizaron `src/Aportes.Web/ListadoExcel.cs` (leyenda), `docs/simulacion-procesos.md` y los tests en `tests/Aportes.Dominio.Tests`.

**Verificación:** la solución compila sin advertencias y pasan los 24 tests. No se corrió una simulación completa con estos cambios.

**Pendientes técnicos:**

- **Corrida real:** la web no graba los vínculos nuevos ni las altas levantadas de `TitularB` y `FamiliarB`. El alta nueva no toma el número interno de `AfiAcumulador`, la provincia ni el apellido de `Nombres.dat`. La web solo simula, así que no afecta al listado.
- **Familiares en el camino de monotributo:** el Clarion pasa a 20 a todos los familiares con SR menor a 100, sin excluir 30, 32, 50 y 52. La web los excluye. Solo cambia el total de familiares.
- **Estado en memoria:** solo existe en el 002. En los otros procesos, si un CUIL se evalúa dos veces, la segunda evaluación sigue partiendo de la base.
- **`Salida` y `DgiAA`:** decidir si la web debe leer `Salida`, como el Clarion.
- Sin commit, sin publicación y sin cambio de versión.
