# Monotributistas (proceso 027): al día pero en 41

FATSA - OSPSA - Área de Sistemas · 16/12/2026

El área consultó por un afiliado (el CUIL va en la nota de envío) que quedó en situación **41 (sin cobertura)** con todas las cuotas pagas. Este informe explica por qué pasó, a cuántos afiliados más les pasa y qué hay que decidir para corregirlo.

## En una frase

El proceso de Monotributo exige un pago por **cada mes desde que el afiliado ingresó**, aunque haya sido hace más de veinte años. Si falta **un solo mes**, por viejo que sea, el titular y su familia pasan a 41. Este afiliado está al día desde hace siete años, pero le faltan meses de 2002 a 2019.

## El caso

| Dato | Valor |
|---|---|
| Ingreso como monotributista | 10/11/2002 |
| Primer pago registrado | noviembre 2016 |
| Meses sin pago registrado | noviembre 2002 a octubre 2016 (168 meses) y octubre 2017 a octubre 2019 (25 meses) |
| Pagos desde noviembre 2019 | **todos los meses**, hasta diciembre 2026, marcados como correctos |

El proceso recorre los meses desde noviembre de 2002 hasta el mes de corte. Encuentra 193 meses sin pago y lo pasa a 41.

**Estado de la ficha hoy:** el 16/12/2026 la ficha se cambió a **40**, con fecha tope 13/01/2027. **La próxima vez que corra el proceso de Monotributo la va a volver a poner en 41**, aunque la fecha tope no haya vencido: el proceso no mira la fecha tope y además la borra. Mientras no se cambie la regla, una corrección de la ficha dura hasta la corrida siguiente.

## A cuántos les pasa

Lo medimos el 16/12/2026 sobre todos los monotributistas:

| Dato | Cantidad |
|---|---|
| Monotributistas | 4.861 |
| En situación 41 | 1.323 |
| De esos 41, con **los 12 meses pagos** de diciembre 2025 a noviembre 2026 | **556** |
| De los 4.861, con fecha de ingreso anterior a su primer pago registrado | 217 |

De los que están en 41 hoy, **556 de 1.323** (cuatro de cada diez) pagaron todo el último año. La cuenta no mira la marca del pago ("correctos", "insuficiente para el grupo" o "sin aportes"), así que alguno de ellos puede estar en 41 por esa marca y no por deuda vieja. Aun así, el problema alcanza a cientos de afiliados.

Los 217 son los que tienen el mismo patrón que este caso: los pagos registrados empiezan después del mes de ingreso. Todos ellos tienen al menos un mes viejo sin pago y, con la regla actual, nunca pueden quedar en 40.

## Un dato que ayuda a decidir

El proceso tiene preparado un control más tolerante: pasar a 41 solo con **3 meses seguidos** sin pagar o **5 meses en total**. Pero ese control no se usa: hoy cualquier mes que falte alcanza para pasar a 41. Eso hace pensar que la intención original era tolerar algunos huecos.

## Las opciones

| Opción | Cómo funciona | Este afiliado quedaría en |
|---|---|---|
| **1. Mirar solo los últimos meses** | Se revisan solo los últimos N meses (por ejemplo 12). Si falta alguno, pasa a 41. | **40** (con 12 meses) |
| **2. Tolerar algunos huecos** | Dentro de los últimos N meses, pasa a 41 solo con 3 meses seguidos sin pagar o 5 en total. | **40** (con 12 meses) |
| **3. Contar desde el primer pago** | Se revisa desde el primer pago registrado y no desde el ingreso. | **41**, por los meses de 2017 a 2019 |

**Propuesta del Área de Sistemas: la opción 1, con 12 meses.** Es la más simple de explicar y de controlar. La diferencia con la 2 es que, con la 1, un solo mes impago del último año alcanza para pasar a 41; con la 2 hacen falta 3 seguidos o 5 en total. Si el área prefiere esa tolerancia, la 2 también resuelve el caso. La opción 3 no lo resuelve.

Cualquiera de las tres se combina con el cambio del mes de corte ("mes en curso menos 1") que el área ya decidió y que se explica en otro informe. El mes de corte es el último mes que se revisa: con la opción 1 o la 2, los N meses se cuentan hacia atrás desde ahí. Ese cambio solo no resuelve este caso.

## Lo que falta decidir

| Tema | Pregunta |
|---|---|
| La regla | ¿Cuál de las tres opciones se aplica? |
| Cuántos meses | Si es la 1 o la 2, ¿cuántos meses hacia atrás se miran? |
| Los que ya están en 41 | Cuando se aplique la regla nueva, la primera corrida va a pasar a 40 a los que estén al día. ¿Se quiere ver antes el listado de esos afiliados? |

Las respuestas se envían al Área de Sistemas. Con ellas se hace el cambio y se prueba en simulación antes de aplicarlo.

## Preguntas frecuentes

**¿Sirve corregirlo a mano?**
Solo hasta la próxima corrida del proceso de Monotributo, que lo vuelve a poner en 41.

**¿Por qué no aparecen pagos anteriores a 2016?**
Para este afiliado, los pagos registrados empiezan en noviembre de 2016. Puede que no haya pagado antes o que esos pagos nunca se hayan cargado. Con la opción 1 o la 2 eso deja de importar.

**¿El cambio puede bajar a 41 a alguien que hoy está en 40?**
Con la opción 1 o la 2, no por meses viejos: la regla nueva es más tolerante que la actual. Sí puede pasar a 41 quien deje de pagar en los últimos meses, igual que ahora.

**¿Cuándo se aplica?**
Cuando el área decida la regla. Antes se corre en simulación para ver a quiénes cambia.
