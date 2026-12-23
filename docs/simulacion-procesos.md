# Qué genera la simulación de cada proceso

Aportes.Web v0.1.5 · 24/11/2026

La aplicación web **no escribe en la base**: cada proceso recorre los datos reales, decide qué haría y lo muestra. Este informe detalla, proceso por proceso, qué se ve en pantalla y en el Excel.

## Común a todos los procesos

### Contadores en pantalla

| Contador | Qué cuenta |
|---|---|
| Leídos | Registros que el proceso recorrió. |
| Modificados | Titulares que el proceso regrabaría, aunque la situación de revista (SR) quede igual. En el listado salen con *Cambia = No*. |
| Familiares | Familiares que se tocarían junto con el titular. Solo se cuentan: no aparecen en el listado, salvo las bajas del 025. |
| Altas | Siempre 0: desde el 06/11/2026 el 002 no da altas. |
| Omitidos | Registros que el proceso deja sin tocar por alguna regla. |
| Errores | Situaciones inconsistentes. |
| Casos en el listado | Filas de la hoja "Casos" del Excel. |

### Regla general (decisión del área, 06/11/2026)

Ningún proceso cambia la situación de un titular o familiar dado de baja (SR 100 o más) ni de uno en SR 30, 32, 50 o 52. En el Clarion había excepciones: el 027 y el 029 pisaban familiares especiales y dados de baja, el 017, el 025 y el 034 tocaban familiares dados de baja, el 009 no excluía 50 ni 52, el 033 no excluía ninguno de los cuatro y el 002 tocaba especiales con alta anterior al 25/09/1998. El titular que no cumple la regla se omite con una línea en el registro.

### Registro

Es el texto que se ve en pantalla. Arranca con una cabecera (nombre, menú, texto de revisión, "Modo seco" y fecha de evaluación), sigue con una línea por cada caso y termina con el resumen de contadores.

### Excel

- **Hoja "Casos":** columnas CUIL, CUIT (solo en el 023), Dato, Actual, Nuevo, Cambia, Motivo y Evaluaciones, con filtros. Si un CUIL aparece más de una vez en la corrida, queda la primera evaluación y *Evaluaciones* cuenta las repeticiones.
- **Hoja "Registro":** el mismo texto de la pantalla.

## 002 · Actualización Aportes

- **Cuándo correrlo:** después de procesar la carga de aportes de AFIP con `dgi2019.exe` (respuesta del área, 20/11/2026). Si no, un aporte recién llegado no se ve.
- **Parámetros:** ninguno. Desde el 12/11/2026 ya no se pide `UltApo.tps`: el último aporte de cada CUIL, de cualquier empleador, se calcula desde `DgiAA` antes de recorrer, sin contar los de ART ni los de CUIL igual a CUIT.
- **Universo:** cruza todo `TitularPadron` (vínculos CUIL-CUIT, en orden de sucursal como el Clarion) contra `DgiAA`. Saltea los CUIT especiales y los empleadores ART. Desde el 24/11/2026 también saltea los aportes que `DgiAA` informa por una ART (el Clarion los tomaba como CUIT nuevo con aporte vigente y pasaba de 20 a 1). Si un empleador está en dos sucursales y una es el vínculo principal, todas se leen como principales con la clase de esa (24/11/2026; el Clarion usaba la clase de la primera sucursal leída).

| Dato | Motivo | Situación nueva |
|---|---|---|
| Situación titular | Aporte vigente (primario, clase X) | 1, o 61 si es clase 11 |
| Situación titular | Aporte vigente (clase 7 o 5) | 1, 2, 3 o 61 |
| Situación titular | Sin aportes vigentes (CUIT …) | 20, 22 (convenio), 60, 25, 27 o 28. El 60 lo decide la clase del vínculo principal, no la del vínculo leído (12/11/2026) |
| Situación titular | CUIT nuevo (el titular existe pero el vínculo no está en el padrón; el CUIT tiene que estar en `Padron`) | Con primario: 1 (61 si es clase 11) si el aporte está vigente, 20 (60) si no. Sin primario: 2 o 25. Con aporte vencido no se toca a quien aporta por otro empleador (12/11/2026) ni a quien está en 21 con fecha tope vigente (18/11/2026) |
| Situación titular | CUIT nuevo (sin establecimiento en Padron): solo si el CUIL tiene cualquier empleador cargado (sin especiales ni ART; desde el 24/11/2026, el Clarion exigía uno con número de CUIT mayor) y el aporte está vigente. Si no, aviso "No existe el establecimiento" y no se toca | Igual que la fila anterior |
| Situación titular | Monotributista con pago vigente (pago del mes anterior o posterior, decisión del 06/11/2026; el Clarion usaba último pago + 4 meses) | 20 |
| Vínculo TitularPadron | Vínculo nuevo con el CUIT de DGI, solo con aporte vigente (24/11/2026; el Clarion lo grababa también vencido si había un empleador con CUIT mayor) | No primario, clase 7, último aporte el período de DGI |

- **Afiliados protegidos (decisión del área, 06/11/2026):** no se cambia la situación de quien tiene la afiliación principal en jubilados (99000000082), personal doméstico (99000000098), monotributo (99000000034), adherentes (99000000058) o desempleados (33637617449), ni de quien está en SR 30, 32, 50 o 52 o dado de baja. Se resuelven en su propio proceso. Queda la línea "protegido" en el registro, y con un CUIT nuevo tampoco se registra el vínculo. Provisorios (99000000066) no es protegido (aclaración del 11/11/2026): es un código interno sin aportes, así que con aportes vigentes por otro CUIT pasa a 1 y si no a 20. El Clarion lo excluía de "Sin aportes vigentes".
- **Sin altas (decisión del área, 06/11/2026):** con aporte vigente y sin titular activo, ni alta nueva ni recuperación desde `TitularB` o `FamiliarB`. Queda la línea "aporte vigente sin titular activo" en el registro.

- **Varias evaluaciones del mismo CUIL:** la simulación recuerda lo que ya hizo con cada titular, y la fila muestra cómo queda al final (Actual es el valor de antes de correr).

- **Omitidos:** intocables (con línea en el registro), titular inexistente, monotributistas 40 a 45, clases 1, 2, 3, 4 y 9, último aporte del vínculo todavía vigente, SR 21 con fecha tope vigente, último aporte del CUIL vigente según `DgiAA` (aporta por otro empleador; vale para "Sin aportes vigentes" y para "CUIT nuevo" con aporte vencido), primario especial y SR no contemplada.
- **Lo que haría y no figura en el listado:** pasar la SR a los familiares.

## 009 · Actualización Adherentes

- **Parámetro:** período de corte (vacío equivale al mes actual).
- **Universo:** vínculos primarios con el CUIT de adherentes. Las cuotas salen de `PagosAdherentes` (WebDB).
- **Decide:** cuenta las cuotas desde el ingreso hasta el corte.
  - 19 si tiene al menos 1 paga y ninguna impaga.
  - 17 si tiene 1 o 2 impagas (el 18 se mantiene si ya lo tenía).
  - 16 en cualquier otro caso.
  - Se replica el error del Clarion: un pago posterior al corte deja las impagas en 0, y el adherente pasa a 19.
- **Caso:** Situación titular, con motivo "N cuotas en ventana, M impagas (último pago AAAAMM)".
- **Omitidos:** intocables y titulares inexistentes.
- **No figura en el listado:** la fecha tope (hoy más los días de gracia) al pasar a 17 o 18, la actualización de `TitularPadron.sUltAporte` con el último pago y los familiares.

## 015 · Afiliados con aportes

- **Universo:** titulares con SR de 20 a 29.
- **Decide:** busca en `DgiAA` un aporte vigente (ventana de 2 meses), sin contar los de ART ni los de CUIL igual a CUIT.
  - Con establecimiento primario pasa a 1, o a 61 si el empleador es clase 11.
  - Sin primario pasa a 2 si el alta en la obra social es 01/01/1993, y a 3 en cualquier otro caso (se replica el 3 aunque el aporte sea clase 7).
- **Caso especial:** si hay aporte pero no hay filas en `TitularPadron`, se regraba la misma SR (*Cambia = No*).
- **Omitidos:** los que no tienen aporte vigente, que suelen ser la mayoría.

## 017 · Jubilados

Desde el 23/12/2026 son cuatro pasos separados como en el Clarion, bajo una sola entrada "Jubilados" del menú Procesos; los pasos se eligen con botones arriba de la pantalla (las dos cargas del `Jubilados.exe`, el `aportes017` y los listados). Cada una se corre cuando corresponde: las cargas, cuando llega su archivo. Todas piden el período de la cápita (AAAAMM).

- **Jubilados: carga de cápitas** (pide el txt de cápitas) y **Jubilados: carga de judicializados** (pide el txt de judicializados, solo cuando ANSES lo manda): leen el txt con el formato del Clarion y le ponen a cada renglón la filial del vínculo principal con jubilados (sin ese vínculo, la 01.00). Corriendo de verdad, reemplazarían las cápitas o los judicializados del período en la tabla `Jubilados` (WebDB). **En la simulación no graban:** informan cuántos renglones leyeron y el total. Si un CUIL se repite en judicializados, toma el primero y avisa, sin cortar. Si el txt no trae ningún renglón válido, da un error.
- **Jubilados: actualización:** trabaja con lo cargado en la tabla `Jubilados` para el período indicado (cápitas y, si se cargaron, judicializados). Como las cargas de la web solo simulan, hoy usa lo que cargó el área con el Clarion. Si el período no tiene cápitas cargadas, avisa y no hace nada; si no tiene judicializados, avisa con una línea "ATENCIÓN".
  - **Primera pasada:** quien tiene el vínculo principal de jubilados y no está en la carga del período pasa a 20.
  - **Segunda pasada:** cada titular de la carga pasa a 1 si tiene cápita, o a 20 si no.
  - **Último aporte:** siempre el período, también al crear el vínculo (decisión del 22/12/2026; el Clarion ponía el mes de hoy).
  - **Omitidos:** CUIL de la carga que no existe en Titular, con una línea en el registro.
  - **No figura en el listado:** el alta o actualización del vínculo jubilados en `TitularPadron` (`sUltAporte`) y los familiares.
- **Jubilados: listados:** con lo cargado en la tabla para el período, los dos PDF "Distribución filiales" (el detalle de cada beneficiario por filial, con el total de la filial y el total de la rendición) y "Totales por filial". Se descargan con sus botones al terminar. No cambia nada.

## 023 · Actualiza ULT_Periodo Aporte

- **Es el único proceso que no toca la situación de revista.**
- **Universo:** vínculos de `TitularPadron` (CUIL, CUIT y sucursal) que también están en `DGIAA`, con el período más nuevo de `DGIAA` para ese CUIL y CUIT.
- **Decide (decisión del área, 16/11/2026):**
  - Si el `sUltAporte` del padrón está vacío (nulo, en blanco, 000000 o un valor que no es período), se completa con el de `DGIAA`. El Clarion dejaba afuera los nulos.
  - Si tiene período, solo se reemplaza por uno más nuevo. El Clarion lo pisaba siempre, aunque `DGIAA` trajera uno más viejo.
- **Caso:** Dato "Último aporte", con columna CUIT. *Actual* es el `sUltAporte` del padrón y *Nuevo* el período de `DGIAA`. Motivo "Vacío en el padrón: se completa con el último de DGIAA" o "DGIAA trae un período más nuevo".
- **Omitidos:** cuando el período de `DGIAA` es igual o más viejo que el del padrón.

## 025 · Desempleados

- **Universo:** vínculos primarios con el CUIT de desempleados. Las cápitas salen de la tabla de cápitas (WebDB), período máximo. Si no hay cápitas, todos pasan a 20.
- **Titular:** pasa a 1 con cápita y a 20 sin cápita.
- **Familiares** (el único proceso que los lista):
  - Si el titular tiene cápita y el familiar no (ni por CUIL ni por documento), aparece el caso "Familiar orden N" con *Nuevo = Baja (motivo 11)*.
  - Los demás familiares pasan a la SR del titular: se cuentan pero no se listan.
- **Errores:** CUIL sin titular.
- **No figura en el listado:** el borrado o la carga de la fecha tope y el registro en `BajasDesempleados`.

## 027 · Monotributistas

- **Universo:** vínculos primarios con el CUIT de monotributo. Los pagos salen de `PagosMonotributo` (DgiDB). El corte es el mes de la fecha de hoy menos 30 días.
- **Decide:**
  - Si falta algún mes entre el ingreso y el corte, si no hay pagos, o si la última marca es 3, titular y familiares pasan a 41.
  - Si no, el titular pasa a 40. El 43 se mantiene hasta cumplir 6 meses del ingreso.
  - Con marca 2 (insuficiente para el grupo) y sin aporte SEO, los familiares pasan a 41.
- **Caso:** motivo "Falta un pago mensual o la última marca es sin aportes" o "Sin meses faltantes".
- **Omitidos:** intocables, titulares inexistentes y marcas no reconocidas (estas con una línea en el registro).

## 029 · Personal Doméstico

- **Universo:** vínculos primarios con el CUIT 99-00000009-8. Mira el último período en `Aportes` (DgiDB), de cualquier concepto, con 4 meses de vigencia.
- **Decide:**
  - Con O02 en ese período el titular pasa a 45, y si no, a 44.
  - Los familiares quedan en 45 si los O16 alcanzan para todos, y si no, en 44.
- **Caso:** motivo "Último período X, O02 sí/no, O16 N".
- **Omitidos:** intocables y titulares inexistentes.

## 033 · Swiss Medical

- **Universo:** vínculos primarios clase 11 con SR 60 o 61. Lee la tabla `Salida`, no `DGIAA`. Ventana de 3 meses.
- **Decide:** con aporte pasa a 61 y sin aporte a 60. No tiene omitidos: todos entran al listado, aunque no cambien.

## 034 · Afiliados con ART

- **Parámetro:** casilla "SR 1 con primario común".
- **Universo:** CUIL cuyo último período en `DgiAA` corresponde a un empleador de `PadronART`, con titular en SR 1, 2 o 3. Desde el 24/11/2026 (decisión del área) quedan afuera los que en ese mismo período también tienen aporte de un empleador (no ART, CUIT distinto del CUIL).
- **Decide:** pasa a 20, sin ventana de vigencia (un ART viejo también cuenta).
- **SR 1 con primario común:** se omite, con una línea en el registro, salvo que la casilla esté marcada.
- **Caso:** motivo "Último período ART X (CUIT Y)".

## 036 · Vínculo de desempleo

Proceso nuevo, no existe en el Clarion (decisión del área, 24/11/2026). Se corre **antes del 025**.

- **Universo:** titulares (parentesco 0) con cápita de desempleo (`Capitas`, WebDB) del mes en curso o del anterior. Con una cápita más vieja no entra.
- **No cambia la situación de revista** de nadie: la pasa a 1 el 025.
- **Decide:**
  - El vínculo principal actual pasa a vínculo común y ANSES (33637617449) queda como principal, clase 5, con último aporte igual al período de la cápita.
  - La sucursal de ANSES es la de la **misma filial** que el principal actual, según `Padron`. En las filiales 8 y 32 ANSES tiene dos sucursales (centro 0 y centro 1): se toma la del mismo centro que el principal.
  - Si ya tenía ANSES de esa filial como vínculo común, se lo marca principal. Si lo tenía de otra filial, ese queda como vínculo común y se agrega el de la filial que corresponde.
- **Caso:** Dato "Vínculo principal". *Actual* es el CUIT, sucursal y filial del principal actual; *Nuevo*, la sucursal y filial de ANSES. El motivo dice el período de la cápita y si se agrega o se marca.
- **Se informan sin cargar** (en el listado con *Cambia = No*): sin vínculo principal, porque no hay de dónde tomar la filial, y filial sin sucursal de ANSES.
- **Omitidos:** CUIL con cápita que no está en Titular, titular dado de baja o en 30, 32, 50 o 52 (regla general), y quien ya tiene ANSES como principal.
- **Modificados:** afiliados a los que se les cambiaría el vínculo principal.

## En simple

Cada proceso es un ensayo: revisa a las personas de su grupo y anota qué le cambiaría a cada una, sin cambiar nada. Deja tres cosas: los totales en pantalla, el detalle paso a paso y un Excel con una fila por persona que dice cómo está, cómo quedaría y por qué.

| Proceso | En pocas palabras |
|---|---|
| 002 | Quién tiene aportes al día y quién no. No toca a jubilados, personal doméstico, monotributistas, adherentes ni desempleados, y no da altas. |
| 009 | Adherentes: al día, con deuda leve o sin cobertura, según las cuotas pagas. |
| 015 | Gente marcada "sin aportes" que en realidad tiene un aporte reciente. |
| 017 | Jubilados: actualización. Jubilados que están o no están en lo cargado del período (cápitas y judicializados), y si tienen cápita. Las cargas y los listados no tienen casos. |
| 023 | Corrige el "último mes con aporte" guardado de cada persona. |
| 025 | Desempleados con o sin cápita; da de baja a familiares sin cápita. |
| 027 | Monotributistas a los que les falta algún pago. |
| 029 | Empleadas domésticas: si el empleador pagó al titular y a la familia. |
| 033 | Swiss Medical: si tienen aporte en los últimos 3 meses. |
| 034 | Personas cuyo último aporte es de una ART: pasan a sin aportes. |
| 036 | A quien cobra desempleo ahora se le pone ANSES como empleador principal, sin cambiarle la filial. |

Hay cosas que el proceso real haría y el Excel no muestra: familiares (salvo bajas en el 025), fechas tope y datos auxiliares.
