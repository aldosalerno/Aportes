# Actualización de Aportes (proceso 002): plan del proceso nuevo

FATSA - OSPSA - Área de Sistemas · 02/12/2026 · Actualizado el 14/12/2026 con las respuestas del área (todas las consultas respondidas)

Este documento explica cómo vamos a armar el proceso nuevo de **Actualización de Aportes** a partir de la consigna que nos enviaron. Este proceso **reemplaza a dos procesos actuales: Actualización de Aportes (002) y Afiliados con aportes (015)**. Al final hay **consultas numeradas (C1 a C13)**. Necesitamos que confirme o corrija cada una antes de empezar a programar.

## En una frase

Una vez por mes, el proceso revisa los aportes que llegaron en **Salida**. Según si al titular le siguen aportando, y quién, le deja la situación de revista que corresponde, a él y a su familia.

## Qué cambia respecto del proceso actual

- **Se arma de nuevo, siguiendo su consigna.** No se copia lo que hace el proceso actual.
- **Reemplaza también al 015 (Afiliados con aportes).** El 015 deja de usarse: lo que hacía (pasar a 1, 2 o 3 a quien estaba sin aportes y volvió a tenerlos) ahora lo hace este proceso. Ver consulta C13.
- **Busca los aportes en Salida**, no en DGIAA.
- **Reconoce los aportes de empleadas domésticas** aunque lleguen con el CUIT del empleador, y no los cuenta.
- **Solo cambia la situación de revista y la fecha tope.** No da altas ni agrega empleadores a los afiliados (ver consulta C1).
- **Cada proceso de Aportes firma lo que modifica** con su propio código. Así se puede saber qué proceso cambió a cada afiliado.

<div style="break-before: page"></div>

## El proceso en un diagrama

Un resumen de todo el proceso en una página. El detalle de cada caso está en las secciones que siguen.

<img src="plan-002-diagrama.svg" alt="Diagrama del proceso 002" style="width:100%">

## Antes de empezar: limpieza de Salida

1. Se hace una **copia completa de Salida**, para poder volver atrás si hace falta.
2. Se borran los aportes de **más de 10 años** (ver consulta C11).

Lo hace Sistemas, sobre la tabla Salida de **AfiliacionesDB**. La tabla Salida de DesarrolloDB no se toca.

## Qué aportes cuentan

### La regla de los 3 meses

Un aporte **cuenta** (está vigente) si su período más 3 meses **alcanza o supera** el mes en que se corre el proceso. Por ejemplo, un aporte de agosto de 2026 cubre hasta noviembre de 2026. La regla vale igual para los aportes de un empleador y para los pagos de monotributo.

| Si el proceso se corre en | Cuentan los aportes de |
|---|---|
| Noviembre de 2026 | Agosto de 2026 en adelante |
| Diciembre de 2026 | Septiembre de 2026 en adelante |

Los 3 meses quedan como un **dato configurable**: si mañana se decide que sean 4, se cambia sin reprogramar.

### Aportes que no se cuentan

| Aporte | Qué hace el proceso |
|---|---|
| De una **ART** (CUIT que está en PadronArt) | Lo ignora y sigue buscando otro aporte vigente. |
| De **personal doméstico** (en los aportes de AFIP, ese empleador aportó por ese afiliado con concepto O02) | Lo ignora y sigue buscando otro aporte vigente. |
| De **monotributo** (el CUIT es igual al CUIL) | Cuenta de una forma especial: ver la situación **1C1**. |

### Si le aportan varios empleadores

*Ana trabaja en la Ferretería Sur (inscripta en el padrón de establecimientos) y en el Bazar Centro (no inscripto). Los dos aportaron por ella en los últimos meses.*

De los empleadores con aporte vigente, el proceso se queda con el que **está en el padrón de establecimientos** (ver consulta C3). Si ninguno está, se queda con el del **aporte más nuevo**. En el ejemplo, decide por la Ferretería Sur.

Ese empleador **solo sirve para decidir el caso** (por ejemplo, 1B1 o 1B2) y figura en el listado para que se pueda controlar. El proceso no lo carga como empleador del afiliado.

## A quién no se toca nunca

- A quien tiene el **CUIL en Intocables** (ver consulta C4).
- A quien tiene como **empleador principal** uno de estos CUIT:

| CUIT | Grupo |
|---|---|
| 99000000082 | Jubilados |
| 99000000034 | Monotributo |
| 99000000058 | Adherentes |
| 99000000098 | Domésticas |
| 33637617449 | Desempleo |

- A los titulares con **situación 16, 17, 18, 19, 30, 32, 40, 41, 42, 44, 45, 50 o 52**. Esos los manejan el carga2 y los procesos de cada grupo. Los familiares siguen otra regla: ver "Familiares" más abajo.
- A los afiliados con **situación mayor a 100**. No debería haber ninguno. Si aparece alguno, se cuenta en el resumen.

## Qué le pasa a cada afiliado

### Parte 1: titulares con empleador principal

Son los titulares con empleador principal y situación 1, 2, 3, 20, 21, 25, 27, 60 o 61. En las tablas, "clase 11" es un titular de prepaga o un unificante (ver consulta C2).

**Regla para todos los casos:** un titular en **60 o 61 que no es clase 11 siempre queda marcado para verificar la afiliación a mano**, porque eso no debería pasar. En las tablas se indica con "(verificar a mano)".

Una **fecha tope vencida** incluye al 21 que no tiene fecha tope.

**1A. No le entra ningún aporte vigente.**
*Juan trabaja en el Taller Norte, que no aporta por él desde mayo.*

| Situación actual | Qué pasa |
|---|---|
| 1 o 20 | Pasa a 20 |
| 21 | Si la fecha tope no venció, no se toca. Si venció, pasa de 21 a 20 |
| 2, 3, 25 o 27 | Pasa a 25 |
| 60 o 61 | Clase 11: pasa a 60. Otra clase: pasa a 20 (verificar a mano) |

**1B1. Le entra un aporte vigente de un empleador inscripto en el padrón de establecimientos.**
*María trabaja en la Panadería Sol, que está en el padrón y aportó por ella en octubre.*

| Situación actual | Qué pasa |
|---|---|
| 1, 20 o 21 | Pasa a 1 |
| 2, 3, 25 o 27 | Pasa a 2 |
| 60 o 61 | Clase 11: pasa a 61. Otra clase: pasa a 1 (verificar a mano) |

**1B2. Le entra un aporte vigente, pero el empleador no está en el padrón de establecimientos.**
*Pedro empezó a trabajar en un comercio que todavía no se inscribió en la obra social.*

| Situación actual | Qué pasa |
|---|---|
| 1 o 20 | Pasa a 20 |
| 21 | Si la fecha tope no venció, no se toca. Si venció, pasa de 21 a 20 |
| 2, 3, 25 o 27 | Queda igual |
| 60 o 61 | Pasa a 60 (si no es clase 11, verificar a mano) |

**1C1, sin otro aporte. El aporte vigente más nuevo es de monotributo y no tiene otro aporte vigente.**
*Laura dejó su trabajo y empezó a pagar el monotributo.*

| Situación actual | Qué pasa |
|---|---|
| 1 o 20 | Pasa a 20 |
| 21 | Si la fecha tope no venció, no se toca. Si venció, pasa de 21 a 20 (consulta C7) |
| 2 o 3 | Pasa a 25 |
| 25 o 27 | Queda igual (ver consulta C6) |
| 60 o 61 | Clase 11: pasa a 61. Otra clase: pasa a 20 (verificar a mano) |

**1C1, con otro aporte. Paga monotributo y además le aporta un empleador inscripto en el padrón.**
*Carlos paga el monotributo y además trabaja en relación de dependencia en una empresa inscripta.*

| Situación actual | Qué pasa |
|---|---|
| 1, 20 o 21 | Pasa a 1 |
| 2, 3, 25 o 27 | Pasa a 2 |
| 60 o 61 | Clase 11: pasa a 61. Otra clase: pasa a 1 (verificar a mano) |

Queda igual que **1B1**.

**1C2. Paga monotributo y además le aporta un empleador que no está en el padrón.**
Queda igual que en **1B2**:
- 1 y 20 pasan a 20.
- El 21 depende de su fecha tope.
- 2, 3, 25 y 27 quedan igual.
- 60 y 61 pasan a 60 (si no es clase 11, verificar a mano).

### Parte 2: titulares sin empleador principal

Solo se miran los titulares con situación 2, 3, 25 o 27. El resto no se toca.

| Caso | Qué pasa |
|---|---|
| **2A.** Le entra un aporte vigente | Pasa a 2 |
| **2B.** No le entra ningún aporte vigente | Pasa a 25 |

Para el que solo paga monotributo, ver la consulta C9.

### Fecha tope

La consigna dice que las situaciones **1, 2, 20, 25 y 40 no llevan fecha tope**. Este proceso nunca deja a nadie en 40. Si el titular queda en 1, 2, 20 o 25 y tenía fecha tope, se la borra **siempre**: aunque ya estuviera en esa situación o el caso diga "queda igual" (consulta C8).

### Familiares

Cuando el proceso cambia la situación o la fecha tope del titular, sus familiares quedan con **la misma situación y la misma fecha tope que el titular**, cualquiera sea la situación que tenían. Solo los familiares en **30, 32, 50 y 52** no se tocan y conservan su fecha tope (consultas C5 y C8). Si el titular no cambia, sus familiares tampoco.
*Ejemplo: un titular pasa a 1 y se le borra la fecha tope. Su familiar en 40 también pasa a 1, sin fecha tope; su familiar en 30 queda en 30 con su fecha tope.*

## Cómo vamos a trabajar

| Etapa | Qué se hace | Quién |
|---|---|---|
| 1 | Copia y limpieza de Salida | Sistemas |
| 2 | Armado del proceso nuevo. Al principio **solo simula: no graba nada** | Sistemas |
| 3 | Listado en Excel, una fila por CUIL (y orden, en los familiares): en qué caso cayó (1A, 1B1, …), de qué situación a qué situación pasaría, y el empleador y el período que decidieron. Los casos para verificar la afiliación a mano quedan marcados en el mismo listado | Sistemas lo genera y el área lo revisa |
| 4 | Correcciones según lo que encuentre el área | Sistemas |
| 5 | Recién con el visto bueno del área, el proceso graba de verdad. En cada corrida se sigue generando el mismo listado, con los casos para verificar a mano | Sistemas y el área |

## Consultas

### Respuestas del área (04/12/2026; C1 el 14/12/2026)

Las respuestas que corrigieron lo que entendimos (C5, C7 y C8) ya están aplicadas en el resto del documento.

| Consulta | Respuesta |
|---|---|
| C1 | Sí. Queda como lo pide la consigna: no agrega empleadores nuevos y el empleador principal no cambia. El proceso solo cambia la situación de revista y la fecha tope. |
| C2 | Sí. |
| C3 | Sí. |
| C4 | Sí. |
| C5 | **No.** Si el titular pasa a 1, los familiares también pasan a 1, salvo los que están en 30, 32, 50 y 52. |
| C6 | Sí. |
| C7 | **No.** El 21 pasa a 20 solo si la fecha tope venció; si no, queda en 21. |
| C8 | **Sí, con una aclaración.** Se borra cuando la situación es una de las que no llevan fecha tope. A los familiares se les borra solo si quedan con la misma situación que el titular: el familiar en 30 conserva su fecha tope. |
| C9 | La Parte 2 queda como se pidió: el monotributo no cuenta. |
| C10 | Correcto. |
| C11 | Sí. |
| C12 | Correcto. |
| C13 | Correcto. |

### Consultas enviadas

**C1. Altas y empleadores nuevos.** El proceso actual da altas y agrega empleadores nuevos a los afiliados. La consigna no lo pide.
Lo entendimos así: el proceso nuevo **solo cambia la situación de revista y la fecha tope**.
*Consecuencia: si a Ana la cubre la Ferretería Sur pero su empleador principal sigue siendo el Bazar Centro, pasa a 1 y su empleador principal sigue siendo el Bazar Centro.*

**C2. Qué clase se mira en 60 y 61.** Un titular puede tener varios empleadores, cada uno con su clase.
Lo entendimos así: la clase del **empleador principal**, no la del empleador que aportó.

**C3. "Está en el padrón de establecimientos".** Un empleador puede tener varias sucursales.
Lo entendimos así: alcanza con que el CUIT figure en el padrón **en cualquier sucursal**.

**C4. Intocables.**
Lo entendimos así: alcanza con que el CUIL figure en Intocables, tanto en la Parte 1 como en la Parte 2, sin mirar otras marcas de esa tabla.

**C5. Familiares que no se tocan.** La consigna nombra 30, 32, 50 y 52.
Lo entendimos así: tampoco se tocan los familiares en **16, 17, 18, 19, 40, 41, 42, 44 y 45**, porque esas situaciones no se modifican nunca en este proceso.
*Ejemplo: un familiar en 40 de un titular que pasa a 1 queda en 40.*

**C6. 1C1 sin otro aporte, situaciones 25 y 27.** La consigna dice "2, 3 pasa a 25" y no nombra 25 ni 27. En 1A, en cambio, el 27 pasa a 25.
Lo entendimos así: en 1C1 sin otro aporte, el **25 y el 27 quedan igual**.

**C7. 1C1 sin otro aporte, situación 21.** La consigna dice "1, 20, 21 pasa a 20". En 1A y 1B2, en cambio, el 21 con fecha tope sin vencer no se toca.
Lo entendimos así: en 1C1 sin otro aporte, el **21 pasa a 20 aunque su fecha tope no haya vencido**.

**C8. Fecha tope cuando la situación no cambia.**
Lo entendimos así: cuando el caso dice **"pasa a" 1, 2, 20 o 25**, la fecha tope **se borra aunque ya estuviera en esa situación**, y a los familiares también se les borra. Cuando el caso dice **"queda igual" o "no se toca"**, no se toca nada, tampoco la fecha tope.
*Ejemplo: en 1B1, un titular en 1 con fecha tope, que sigue en 1, queda sin fecha tope, y sus familiares también. En 1B2, un titular en 25 con fecha tope queda igual, con su fecha tope.*

**C9. Parte 2, titular que solo paga monotributo.** La consigna no lo dice. En la Parte 1 (1C1) el monotributo tiene un efecto propio: por ejemplo, el 27 queda igual.
Lo entendimos así: en la Parte 2 el monotributo **no cuenta** y se trata como 2B.
*Ejemplo: un titular sin empleador principal, en 27, que solo paga el monotributo, pasa a 25. Si en la Parte 1 queda igual, quizá aquí también debería quedar igual.*

**C10. Dos empleadores principales.** No debería pasar, pero si un titular tiene dos empleadores principales no se sabe cuál mirar.
Lo entendimos así: el proceso **no lo toca** y lo marca para corregir a mano.

**C11. Limpieza de Salida, desde cuándo.**
Lo entendimos así: se conservan los últimos 10 años **contados desde el mes en que se corra la limpieza**. Si se corre en diciembre de 2026, se conserva desde diciembre de 2016.

**C12. Limpieza de Salida, períodos mal cargados.** Puede haber aportes con el período vacío o con letras.
Lo entendimos así: esos registros **no se borran**: se cuentan y se informan.

**C13. Lo que hacía el 015 y queda afuera.** El 015 miraba a los titulares en **cualquier situación de 20 a 29** (por ejemplo 22 y 28, sin aportes con convenio de pago) y, si volvían a tener aportes, los pasaba a 1, 2, 3 o 61. El proceso nuevo, según la consigna, solo mira 1, 2, 3, 20, 21, 25, 27, 60 y 61.
Lo entendimos así: los titulares en **22, 28 y las demás situaciones de 20 a 29 que la consigna no nombra no se tocan**, aunque vuelvan a tener aportes.
*Ejemplo: un titular en 22 cuyo empleador vuelve a aportar queda en 22. Con el 015, pasaba a 1.*

### Lo que define Sistemas

- Los **códigos de firma de cada proceso**, uno por cada proceso de Aportes.
