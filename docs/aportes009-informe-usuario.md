# Actualización de Adherentes (proceso 009): qué hace

Sistemas · 02/12/2026

Este informe cuenta qué hace hoy el programa "Actualización Adherentes" del sistema anterior. Sale de leer el programa original línea por línea, así que describe lo que **realmente** hace, incluidos los errores, y no lo que se suponía que hiciera.

## En una frase

El programa revisa, adherente por adherente, cuántas cuotas pagó y cuántas debe desde que ingresó. Según eso lo deja **al día**, **con deuda leve** o **con deuda grave**, y a su familia en la misma situación.

## Qué le pide a quien lo corre

Un solo dato: el **mes de corte**, escrito como año y mes juntos (por ejemplo `202611` para noviembre de 2026). Es el último mes que se tiene en cuenta: las cuotas se cuentan **hasta ese mes inclusive**.

Después de eso aparece una ventana con una barra de avance y el CUIL del adherente que se está revisando. El programa no muestra ni imprime ningún listado al terminar (ver el punto 9 de "Cosas raras").

## A quiénes revisa

A todos los afiliados que figuran en el padrón como **adherentes** (CUIT 99-00000005-8) con esa afiliación marcada como la principal. Los revisa en orden de CUIL.

Se saltea a una sola clase de personas: las que están en la **lista de intocables**. A esos no los cambia nunca.

## Cómo cuenta las cuotas

Para cada adherente, el programa arma un calendario que empieza en el **mes en que ingresó como adherente** y termina en el **mes de corte**. Después recorre las cuotas pagas y va tachando meses.

| Regla | Ejemplo |
|---|---|
| Cada cuota cuenta para el **mes al que corresponde**, no para el día en que se pagó. | Si alguien paga hoy la cuota de marzo de 2024, ese marzo queda saldado. |
| Se mira desde el **ingreso como adherente**, no desde el alta en la obra social. | Si alguien está en la obra social desde 2010 pero es adherente desde 2025, se cuenta desde 2025. |
| Las cuotas de meses **anteriores al ingreso** no cuentan. | Una cuota de diciembre de 2024 para alguien que ingresó en enero de 2025 se ignora. |
| Una cuota pagada **dos veces** cuenta una sola vez. | Dos pagos de mayo valen como un mes pago. |
| Los meses impagos del medio **cuentan siempre**, por más viejos que sean. | Si alguien no pagó tres meses de 2024 y desde entonces pagó todo, sigue debiendo esos tres. |

Al final le quedan dos números: **cuotas pagas** y **cuotas impagas** dentro de ese calendario.

## Qué situación le pone al titular

| Resultado del recuento | Situación que recibe |
|---|---|
| Pagó al menos una cuota y **no debe ninguna** | **19** (al día) |
| Pagó al menos una cuota y **debe 1 o 2** | **17** (deuda leve), salvo que ya estuviera en **18**: en ese caso queda en 18 |
| **Debe 3 o más**, o **no tiene ninguna cuota paga** en el período | **16** (deuda grave) |

Los nombres entre paréntesis describen lo que hace el programa. Los nombres oficiales de cada situación están en la tabla de situaciones de revista.

El programa **nunca pone a nadie en 18**. Solo respeta el 18 si la persona ya lo tenía.

## El plazo (fecha tope) de quien debe 1 o 2 cuotas

Cuando el adherente queda con deuda leve, a veces el programa le pone una **fecha tope**: el día de hoy más los días de gracia que tiene configurada la situación 17.

| Situación que tenía antes | Situación nueva | ¿Le pone fecha tope? |
|---|---|---|
| 19 (al día) | 17 | Sí, nueva |
| 17 | 17 | Sí, **la renueva**: el plazo vuelve a empezar en cada corrida |
| 18 | 18 | Sí, con los días de la situación **17** |
| 16 o cualquier otra | 17 | No: queda la fecha que ya tenía, aunque esté vencida |

Cuando el adherente queda en 19 o en 16, la fecha tope no se toca.

## La familia

Los familiares del adherente reciben **la misma situación que el titular**, y la misma fecha tope cuando el titular recibe una.

Quedan afuera solo los familiares que estén:

- en situación **30** o **32**, o
- **dados de baja** (situación 100 o más).

Los familiares en situación **50** o **52** sí se cambian.

## Lo que además anota

- **Último pago:** en la ficha del adherente en el padrón anota el último mes pagado. Si el adherente no tiene ninguna cuota que cuente, ese dato **queda en blanco**, aunque antes tuviera algo.
- **Marca de cambio:** cada ficha que toca queda con la fecha y hora del cambio, el código del proceso y la marca para que el cambio se transmita al resto de los sistemas.
- **Fecha de actualización:** al terminar, deja anotado en el registro de actualizaciones del sistema que el proceso se corrió ese día y con qué mes de corte.

## Pausas durante el proceso

Cada 200 cambios aproximadamente, el programa revisa si hay muchos cambios pendientes de transmitir (10 o más). Si los hay, se detiene, muestra la palabra **"Detenido"** y vuelve a mirar cada un minuto hasta que se descomprime. Por eso una corrida puede tardar bastante más de lo esperado sin que haya ningún error.

## Ejemplos

Todos con mes de corte **noviembre 2026**, salvo el último.

| Adherente | Qué pasó | Recuento | Resultado |
|---|---|---|---|
| **Ana** | Ingresó en enero de 2026 y pagó todas las cuotas hasta noviembre. | 11 pagas, 0 impagas | **19** |
| **Bruno** | Ingresó en marzo de 2026 y pagó hasta septiembre. No pagó octubre ni noviembre. Estaba en 19. | 7 pagas, 2 impagas | **17**, con fecha tope nueva |
| **Carla** | Ingresó en enero de 2026 y pagó hasta agosto. | 8 pagas, 3 impagas | **16** |
| **Diego** | Ingresó en enero de 2024. No pagó marzo, abril ni mayo de 2024. Desde junio de 2024 pagó todo. | 32 pagas, 3 impagas | **16**, aunque hace más de dos años que paga todo |
| **Elena** | Ingresó en enero de 2026. Pagó hasta junio, no pagó de julio a octubre y pagó noviembre. El programa se corre con corte **octubre**. | 6 pagas, 0 impagas | **19**, aunque debe cuatro meses (ver el punto 1 de abajo) |

## Cosas raras del sistema anterior

Estos son comportamientos del programa original que conviene conocer. Algunos parecen errores.

1. **Un pago posterior al corte borra la deuda reciente.** Si el adherente tiene una cuota paga de un mes **posterior** al corte, el programa deja de contar los meses impagos que hay entre su último pago y el corte. Es el caso de Elena: debe julio, agosto, septiembre y octubre, pero queda al día. Los meses impagos más viejos (los del medio) sí se siguen contando. Pasa sobre todo cuando se corre con un mes de corte anterior al actual.
2. **Si se deja vacío el mes de corte, todos quedan en 16.** El programa no controla lo que se escribe. Con el dato vacío, todas las cuotas le parecen posteriores al corte, no cuenta ninguna, y **todos los adherentes y sus familias pasan a 16**. Tampoco controla que el mes esté bien escrito.
3. **No mira la situación del titular antes de cambiarla.** Si un titular dado de baja, o en una situación especial, sigue figurando como adherente en el padrón, el programa le pone 16, 17 o 19 igual.
4. **Cambia a los familiares en 50 y 52.** Solo protege a los que están en 30, 32 o dados de baja.
5. **La deuda vieja nunca se perdona.** Tres meses impagos de hace años dejan al adherente en 16 para siempre, salvo que esos meses se paguen (caso Diego).
6. **El plazo de la deuda leve se renueva solo.** Quien está en 17 y sigue debiendo 1 o 2 cuotas recibe una fecha tope nueva cada vez que se corre el programa.
7. **Quien pasa de 16 a 17 no recibe plazo nuevo.** Queda con la fecha tope que tenía, aunque esté vencida.
8. **El 18 usa los días de gracia del 17.** No usa los suyos.
9. **No hay listado.** El programa no deja escrito a quién cambió ni por qué. Solo se puede rastrear después buscando las fichas que quedaron marcadas con la fecha y el código del proceso.
10. **Un cartel para una persona puntual.** Cuando llega al adherente con CUIL 27-06434481-7, el programa muestra una ventanita con su cantidad de cuotas pagas y **se frena hasta que alguien aprieta Aceptar**. Quedó de una prueba vieja.
11. **No controla que exista la ficha del titular.** Si un adherente figura en el padrón pero no tiene ficha de titular, el resultado no es confiable.

## Ya resuelto para la versión nueva

El 06/11/2026 el área decidió una regla general para todos los procesos de aportes: **no se cambia la situación de nadie dado de baja ni en situación 30, 32, 50 o 52**, sea titular o familiar. Eso resuelve los puntos 3 y 4.

## Lo que falta decidir

| Tema | Pregunta |
|---|---|
| Punto 1: pago posterior al corte | ¿Se mantiene como está o se cuentan los meses impagos hasta el corte, sin importar los pagos posteriores? |
| Punto 2: mes de corte vacío | ¿Se toma el mes actual o se obliga a escribirlo? |
| Punto 5: deuda vieja | ¿Se cuenta desde el ingreso, como ahora, o solo los últimos meses? ¿Cuántos? |
| Puntos 6 y 7: fecha tope | ¿El plazo se renueva en cada corrida? ¿Quien pasa de 16 a 17 recibe plazo nuevo? |
| Punto 8: situación 18 | ¿Usa los días de gracia del 17 o los propios? |
| Punto 9: listado | ¿Se quiere un listado de los cambios de cada corrida? |
