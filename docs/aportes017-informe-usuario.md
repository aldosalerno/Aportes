# Jubilados (proceso 017): qué hace ahora

FATSA - OSPSA - Área de Sistemas · 22/12/2026

Este informe cuenta qué hace el proceso "Jubilados" en el sistema nuevo. Antes eran dos programas separados: uno cargaba los archivos de cápitas y sacaba los listados, y otro, más tarde, actualizaba la situación de los jubilados. Ahora es **un solo proceso** que hace todo seguido y de la misma forma, con dos cambios: el último aporte (ver el paso 4) y los CUIL repetidos en el archivo de judicializados (ver "Renglones que no se toman").

Por ahora el proceso **simula**: muestra qué haría y saca los listados, pero **no graba nada** en la base de datos.

## En una frase

Con los archivos de cápitas del mes, el proceso los carga, saca los dos listados por filial y decide qué jubilados quedan en situación **1** (activo, porque cobran cápita) y cuáles en situación **20** (sin aportes), junto con su familia.

## Dónde está y qué le pide a quien lo corre

El proceso está en el menú **Procesos**, opción **Jubilados**.

| Dato | Cómo se carga | ¿Obligatorio? |
|---|---|---|
| **Período de la cápita** | Se escribe en el casillero "Período de la cápita": año y mes juntos, por ejemplo `202612` para diciembre de 2026. | Sí |
| **Archivo de cápitas** | Botón **Elegir txt de cápitas**. | Sí |
| **Archivo de judicializados** | Botón **Elegir txt de judicializados**. | No: solo si ANSES mandó el archivo |

Hasta que estén el período y el archivo de cápitas, el botón **Simular** no se habilita. Debajo de cada botón aparece el nombre del archivo elegido.

## Paso 1: carga de cápitas

Lee el archivo de cápitas. Cada renglón es un titular o un familiar, y todos quedan asociados al CUIL del titular. El importe del renglón es la cápita.

Cuando el proceso grabe de verdad, borrará las cápitas que ya estaban cargadas para ese período y cargará las nuevas. Así se puede volver a correr el mismo período sin duplicar nada.

## Paso 2: carga de judicializados

Se hace después de la de cápitas y **solo si se eligió el archivo**. Cada renglón es un titular; el importe del concepto es la cápita.

- **Si se eligió el archivo:** se reemplazan los judicializados de ese período por los del archivo.
- **Si no se eligió:** quedan los judicializados de ese período que ya estaban cargados.

## Renglones que no se toman

En los dos archivos, algunos renglones no se toman y cada uno queda anotado en el registro (el texto que aparece en pantalla al terminar, que también está en la hoja Registro del Excel):

| Caso | Qué hace |
|---|---|
| Renglón con un CUIL que no es un número | Lo saltea. |
| En judicializados, el mismo CUIL más de una vez | Toma el primero, saltea los demás y **sigue con el resto del archivo**. |
| En cápitas, el mismo parentesco y documento más de una vez | Toma el primero y saltea los demás. |
| Renglones vacíos | Los ignora sin anotar nada. |

Si un archivo elegido **no trae ningún renglón que se pueda leer**, el proceso se detiene sin evaluar a nadie y no salen los listados.

## Paso 3: los dos listados

Salen en PDF, con los botones **Distribución filiales (PDF)** y **Totales por filial (PDF)**. Llevan el título "LIQUIDACION DE CAPITAS DE JUBILADOS" con el período y suman cápitas y judicializados del período.

| Listado | Qué muestra |
|---|---|
| **Distribución filiales** | Una hoja por filial con cada beneficiario: beneficio, CUIL, parentesco, nombre, fecha de nacimiento y cápita. Al terminar cada filial, su total; al final de todo, el **Total Rendición**. |
| **Totales por filial** | Una línea por filial y centro (por ejemplo 08.01) con el total de cápitas, y el total general. |

Igual que hasta ahora:

- en los renglones de cápitas el beneficio sale en **0** y la fecha de nacimiento sale vacía: de ese archivo no se toman esos dos datos;
- cada jubilado va a la filial de su afiliación como jubilado (CUIT 99-00000008-2) marcada como principal; si no tiene esa afiliación, va a la filial **01.00**.

Mientras el proceso simule, los dos listados llevan la leyenda "Simulación: no se grabó en la base".

## Paso 4: decide la situación de cada jubilado

El proceso hace dos vueltas sobre lo cargado para el período (cápitas y judicializados).

**Primera vuelta: los que ya no están.** Revisa a todos los afiliados que tienen como afiliación principal la de jubilados. Si alguno **no figura como titular en lo cargado**, queda en situación **20** (sin aportes).

**Segunda vuelta: los que están.** Revisa a cada titular cargado:

| Situación en lo cargado | Situación que recibe |
|---|---|
| Tiene cápita (importe mayor que cero) | **1** (activo) |
| No tiene cápita (importe cero) | **20** (sin aportes) |

**A quiénes no toca, en ninguna de las dos vueltas:**

- a titulares dados de baja (situación 100 o más) o en situación **30**, **32**, **50** o **52**; quedan anotados en el registro;
- a quienes no están dados de alta como titulares. Si están en lo cargado, quedan anotados en el registro. Si solo tienen la afiliación de jubilados, el proceso los saltea sin anotar nada.

**La familia:** los familiares reciben la misma situación que el titular, salvo los que estén dados de baja o en situación 30, 32, 50 o 52.

**El último aporte:** a cada titular que evalúa en la segunda vuelta, también a los que quedan en 20 porque el importe es cero, le anota como último aporte **el período de la cápita** en su afiliación como jubilado. Si no tenía esa afiliación, se la crea con ese período, en la filial 01.00, y queda como principal solo si no tiene otra afiliación principal.

Esto último **no se ve en ninguna parte de la simulación**: ni en pantalla ni en el Excel se informa a quién se le anotaría o se le crearía la afiliación.

## Qué se ve al terminar

### Los contadores

| Contador | Qué cuenta en este proceso |
|---|---|
| **Leídos** | Los titulares revisados en las dos vueltas. Quien tiene la afiliación principal de jubilados y además está en lo cargado se cuenta dos veces, y quien figura dos veces en lo cargado (por ejemplo, en cápitas y en judicializados) también. |
| **Modificados** | Los titulares a los que se les pondría situación 1 o 20, aunque ya la tuvieran. Quien figura dos veces en lo cargado se cuenta dos veces. |
| **Familiares** | Los familiares que recibirían la situación del titular. Solo se cuentan. |
| **Altas** | Siempre 0. Las afiliaciones como jubilado que se crearían no se cuentan acá. |
| **Omitidos** | Los titulares que el proceso no toca (ver "A quiénes no toca"). |
| **Errores** | Un archivo elegido sin ningún renglón que se pueda leer, u otro problema que detiene el proceso. |
| **Casos en el listado** | Las filas de la hoja Casos del Excel. |

### Los archivos para descargar

| Botón | Contenido |
|---|---|
| **Descargar Excel** | Hoja **Casos**: una fila por cada titular al que se le pondría situación 1 o 20, con las columnas CUIL, Dato, Actual (la situación de hoy), Nuevo (la que recibiría), Cambia (No si queda igual), Motivo y Evaluaciones. Hoja **Registro**: el mismo texto que se ve en pantalla. |
| **Distribución filiales (PDF)** | El primer listado del paso 3. |
| **Totales por filial (PDF)** | El segundo listado del paso 3. |

En la hoja Casos no figuran los familiares (solo se cuentan) ni los titulares que el proceso no toca: esos quedan en el Registro. Si un titular figura dos veces en lo cargado (por ejemplo, en cápitas y en judicializados), ocupa una sola fila, muestra cómo queda al final (manda judicializados, que se revisa después) y Evaluaciones dice 2.

## Qué cambió respecto del sistema anterior

| Antes | Ahora |
|---|---|
| Dos programas: uno para cargar los archivos y sacar los listados, y otro para actualizar la situación. | Un solo proceso que hace todo seguido, en el mismo orden. |
| Al crear la afiliación como jubilado, el último aporte era el mes en que se corría el proceso. | El último aporte es **siempre el período de la cápita**. |
| Con un CUIL repetido en judicializados, la carga se detenía en ese renglón. | Toma el primero, lo anota y sigue. |
| Los listados se imprimían desde el programa. | Los listados salen en PDF, con las mismas columnas y totales. |
| Había una opción "Cantidad por filial" en el menú Consultas. | No está en el sistema nuevo. |

## Preguntas frecuentes

**¿Esto ya cambia algo en la base?**
No. Por ahora el proceso solo simula: muestra qué haría, saca los listados y no graba nada.

**ANSES todavía no mandó el archivo de judicializados. ¿Puedo correrlo igual?**
Sí. Se toman los judicializados de ese período que ya estaban cargados de una corrida anterior. Cuando llegue el archivo, se vuelve a correr con los dos archivos.

Atención: si para ese período todavía no hay judicializados cargados, el registro lo avisa con una línea que empieza con "ATENCIÓN", y los judicializados que tienen como principal la afiliación de jubilados aparecen quedando en situación 20. En ese caso conviene esperar el archivo de ANSES.

**¿Por qué un jubilado no aparece en la hoja Casos?**
Puede pasar por varias razones:

- está dado de baja o en situación 30, 32, 50 o 52: figura en el Registro;
- está en lo cargado pero no está dado de alta como titular: figura en el Registro;
- solo tiene la afiliación de jubilados y no está dado de alta como titular: no figura en ningún lado;
- no está en lo cargado y su afiliación principal no es la de jubilados: el proceso no lo revisa;
- es un familiar: los familiares solo se cuentan.

**¿Por qué el contador Leídos da más que la cantidad de jubilados?**
Porque cuenta las dos vueltas: quien tiene la afiliación principal de jubilados y además está en lo cargado se cuenta dos veces. También se cuenta dos veces quien figura en cápitas y en judicializados.

**¿Por qué la fecha de nacimiento sale vacía en algunos renglones del listado?**
Del archivo de cápitas no se toma la fecha de nacimiento, igual que hasta ahora. En los judicializados sí aparece. Si la necesitan en el listado, hay que pedirlo como cambio.

**¿Cómo sé a quién le crearía la afiliación como jubilado?**
Hoy la simulación no lo muestra. Si lo necesitan ver, hay que pedirlo como cambio.
