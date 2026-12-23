# Jubilados (proceso 017): qué hace ahora

FATSA - OSPSA - Área de Sistemas · 23/12/2026

Este informe cuenta cómo funciona "Jubilados" en el sistema nuevo. Como en el sistema anterior, son cuatro pasos separados, que se corren en este orden y cada uno cuando corresponde.

1. **Carga de cápitas:** cuando ANSES manda el archivo de cápitas.
2. **Carga de judicializados:** solo si ANSES manda el archivo de judicializados.
3. **Actualización:** decide qué jubilados quedan activos y cuáles sin aportes.
4. **Listados:** saca los dos listados por filial en PDF.

Los cambios respecto del sistema anterior están al final, en "Qué cambió respecto del sistema anterior".

Por ahora todo **simula**: muestra qué haría, pero **no graba nada** en la base de datos. Por eso, mientras tanto, la actualización y los listados trabajan con las cápitas y los judicializados que ya están cargados con el sistema anterior.

## Dónde está y qué pide cada paso

En el menú **Procesos** hay una sola opción, **Jubilados**. Al entrar se abre el primer paso, y arriba de la pantalla están los botones de los cuatro pasos para pasar de uno a otro: **1. Carga de cápitas**, **2. Carga de judicializados**, **3. Actualización** y **4. Listados**.

Todos piden el **período de la cápita**: año y mes juntos, por ejemplo `202612` para diciembre de 2026. Al cambiar de paso, el período escrito se mantiene.

| Paso | Qué más pide |
|---|---|
| **1. Carga de cápitas** | El archivo de cápitas, con el botón **Elegir txt de cápitas**. |
| **2. Carga de judicializados** | El archivo de judicializados, con el botón **Elegir txt de judicializados**. |
| **3. Actualización** | Nada más. |
| **4. Listados** | Nada más. |

Hasta que esté todo lo que pide, el botón **Simular** no se habilita. Debajo del botón del archivo aparece el nombre del archivo elegido.

## 1. Carga de cápitas

Lee el archivo de cápitas del período. Cada renglón es un titular o un familiar, y todos quedan asociados al CUIL del titular. El importe del renglón es la cápita. Cada renglón va a la filial de la afiliación como jubilado (CUIT 99-00000008-2) marcada como principal; si no la tiene como principal, va a la filial **01.00**.

Al terminar informa cuántos renglones leyó (titulares y familiares) y el total de las cápitas. Cuando grabe de verdad, reemplazará las cápitas que ya estaban cargadas para ese período. Así se puede volver a cargar el mismo período sin duplicar nada.

## 2. Carga de judicializados

Se corre **solo cuando ANSES manda el archivo**, después de la carga de cápitas. Cada renglón es un titular; el importe del concepto es la cápita. La filial se asigna igual que en las cápitas.

Al terminar informa cuántos renglones leyó y el total. Cuando grabe de verdad, reemplazará los judicializados de ese período. Si ANSES no manda el archivo, este paso no se corre y no se asume nada sobre los judicializados.

## Renglones que no se toman

En las dos cargas, algunos renglones no se toman y cada uno queda anotado en el registro (el texto que aparece en pantalla al terminar, que también está en la hoja Registro del Excel):

| Caso | Qué hace |
|---|---|
| Renglón con un CUIL inválido (por ejemplo, que no es un número) | Lo saltea. |
| En judicializados, el mismo CUIL más de una vez | Toma el primero, saltea los demás y **sigue con el resto del archivo**. |
| En cápitas, el mismo parentesco y documento más de una vez | Toma el primero y saltea los demás. |
| Renglones vacíos | Los ignora sin anotar nada. |

Si el archivo **no trae ningún renglón que se pueda leer**, la carga se detiene con un error.

## 3. Actualización

Trabaja con lo cargado para el período: las cápitas y, si se cargaron, los judicializados.

- Si el período **no tiene cápitas cargadas**, avisa y no hace nada.
- Si el período **no tiene judicializados cargados**, avisa con una línea que empieza con "ATENCIÓN" y sigue (ver la pregunta frecuente sobre judicializados).

Hace dos vueltas:

**Primera vuelta: los que ya no están.** Revisa a todos los afiliados que tienen como afiliación principal la de jubilados. Si alguno **no figura como titular en lo cargado**, queda en situación **20** (sin aportes).

**Segunda vuelta: los que están.** Revisa a cada titular cargado:

| Situación en lo cargado | Situación que recibe |
|---|---|
| Tiene cápita (importe distinto de cero) | **1** (activo) |
| No tiene cápita (importe cero) | **20** (sin aportes) |

**A quiénes no toca, en ninguna de las dos vueltas:**

- a titulares dados de baja (situación 100 o más) o en situación **30**, **32**, **50** o **52**; quedan anotados en el registro;
- a quienes no están dados de alta como titulares. Si están en lo cargado, quedan anotados en el registro. Si solo tienen la afiliación de jubilados, el proceso los saltea sin anotar nada.

**La familia:** los familiares reciben la misma situación que el titular, salvo los que estén dados de baja o en situación 30, 32, 50 o 52.

**El último aporte:** a cada titular que evalúa en la segunda vuelta, también a los que quedan en 20 porque el importe es cero, le anota como último aporte **el período de la cápita** en su afiliación como jubilado. Si no tenía esa afiliación, se la crea con ese período, en la filial 01.00, y queda como principal solo si no tiene otra afiliación principal.

Esto último **no se ve en ninguna parte de la simulación**: ni en pantalla ni en el Excel se informa a quién se le anotaría o se le crearía la afiliación.

## 4. Listados

Con lo cargado para el período (cápitas y judicializados), saca los dos listados. Al terminar aparecen los botones **Distribución filiales (PDF)** y **Totales por filial (PDF)**; cada listado se arma al apretar su botón. Llevan el título "LIQUIDACION DE CAPITAS DE JUBILADOS" con el período. Este paso no cambia nada. Si el período no tiene nada cargado, avisa y no salen los listados.

| Listado | Qué muestra |
|---|---|
| **Distribución filiales** | Una hoja por filial con cada beneficiario: beneficio, CUIL, parentesco, nombre, fecha de nacimiento y cápita. Al terminar cada filial, su total; al final de todo, el **Total Rendición**. |
| **Totales por filial** | Una línea por filial y centro (por ejemplo 08.01) con el total de cápitas, y el total general. |

Igual que hasta ahora, en los renglones de cápitas el beneficio sale en **0** y la fecha de nacimiento sale vacía: de ese archivo no se toman esos dos datos.

Mientras el sistema simule, los dos listados llevan la leyenda "Simulación: no se grabó en la base".

## Qué se ve al terminar la actualización

### Los contadores

| Contador | Qué cuenta |
|---|---|
| **Leídos** | Los titulares revisados en las dos vueltas. Quien tiene la afiliación principal de jubilados y además está en lo cargado se cuenta dos veces, y quien figura dos veces en lo cargado (por ejemplo, en cápitas y en judicializados) también. |
| **Modificados** | Los titulares a los que se les pondría situación 1 o 20, aunque ya la tuvieran. Quien figura dos veces en lo cargado se cuenta dos veces. |
| **Familiares** | Los familiares que recibirían la situación del titular. Solo se cuentan. |
| **Altas** | Siempre 0. Las afiliaciones como jubilado que se crearían no se cuentan acá. |
| **Omitidos** | Los titulares que el proceso no toca (ver "A quiénes no toca"). |
| **Errores** | Un período sin cápitas cargadas, u otro problema que detiene el proceso. |
| **Casos en el listado** | Las filas de la hoja Casos del Excel. |

En las dos cargas y en los listados, **Leídos** es la cantidad de renglones leídos.

### El Excel

El botón **Descargar Excel** baja dos hojas. La hoja **Casos** tiene una fila por cada titular al que la actualización le pondría situación 1 o 20, con las columnas CUIL, Dato, Actual (la situación de hoy), Nuevo (la que recibiría), Cambia (No si queda igual), Motivo y Evaluaciones. La hoja **Registro** tiene el mismo texto que se ve en pantalla. En las cargas y en los listados la hoja Casos sale vacía.

En la hoja Casos no figuran los familiares (solo se cuentan) ni los titulares que el proceso no toca: esos quedan en el Registro. Si un titular figura dos veces en lo cargado (por ejemplo, en cápitas y en judicializados), ocupa una sola fila, muestra cómo queda al final (manda judicializados, que se revisa después) y Evaluaciones dice 2.

## Qué cambió respecto del sistema anterior

| Antes | Ahora |
|---|---|
| La actualización tomaba sola el último período cargado. | El período se escribe en pantalla. Si no tiene cápitas cargadas, avisa y no hace nada. |
| Al crear la afiliación como jubilado, el último aporte era el mes en que se corría el proceso. | El último aporte es **siempre el período de la cápita**. |
| Con un CUIL repetido en judicializados, la carga se detenía en ese renglón. | Toma el primero, lo anota y sigue. |
| Los listados se imprimían desde el programa. | Los listados salen en PDF, con las mismas columnas y totales. |
| Había una opción "Cantidad por filial" en el menú Consultas, que no hacía nada. | No está en el sistema nuevo. |

## Preguntas frecuentes

**¿Esto ya cambia algo en la base?**
No. Por ahora todo simula: muestra qué haría, saca los listados y no graba nada.

**Si cargo las cápitas en el sistema nuevo, ¿la actualización las usa?**
Todavía no. Mientras simule, la carga no graba, así que la actualización y los listados usan lo que está cargado con el sistema anterior.

**ANSES todavía no mandó el archivo de judicializados. ¿Puedo correr la actualización igual?**
Sí, pero sin judicializados: el registro lo avisa con "ATENCIÓN", y los judicializados que tienen como principal la afiliación de jubilados y no vienen en las cápitas quedan en situación 20. Si el archivo llega después, se carga y se vuelve a correr la actualización del mismo período.

**¿Qué pasa si corro la actualización sin haber cargado las cápitas del mes?**
Avisa que el período no tiene cápitas cargadas y no hace nada.

**¿Por qué un jubilado no aparece en la hoja Casos?**
Puede pasar por varias razones:

- está dado de baja o en situación 30, 32, 50 o 52: figura en el Registro;
- está en lo cargado pero no está dado de alta como titular: figura en el Registro;
- solo tiene la afiliación de jubilados y no está dado de alta como titular: no figura en ningún lado;
- no está en lo cargado y su afiliación principal no es la de jubilados: el proceso no lo revisa;
- es un familiar: los familiares solo se cuentan.

**¿Por qué la fecha de nacimiento sale vacía en algunos renglones del listado?**
Del archivo de cápitas no se toma la fecha de nacimiento, igual que hasta ahora. En los judicializados sí aparece. Si la necesitan en el listado, hay que pedirlo como cambio.

**¿Cómo sé a quién le crearía la afiliación como jubilado?**
Hoy la simulación no lo muestra. Si lo necesitan ver, hay que pedirlo como cambio.
