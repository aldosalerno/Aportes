# Actualización de Aportes (proceso 002), explicada fácil

Sistemas · 25/11/2026

Esta guía cuenta qué hace el programa "Actualización de Aportes" sin palabras técnicas. Si necesita el detalle completo, está en el informe *Proceso 002 · Actualización de Aportes: qué hace realmente*.

## En una frase

Una vez por mes, el programa revisa si el empleador de cada afiliado pagó los aportes a la obra social. Si los pagó, el afiliado y su familia quedan con cobertura. Si no los pagó, pasan a "sin aportes".

## Las dos listas que compara

El programa trabaja con dos listas y las pone una al lado de la otra.

| Lista | Qué dice | De dónde sale |
|---|---|---|
| **Lista A: quién trabaja dónde** | "María trabaja en la Panadería Sol". Una persona puede trabajar en varios lugares, y uno de ellos es su **empleador principal**. | La carga la obra social. |
| **Lista B: quién pagó por quién** | "La Panadería Sol pagó aportes por María; el último pago fue de septiembre". | La manda AFIP todos los meses. |

Las dos listas están ordenadas igual, como dos mazos de cartas ordenados por número de CUIL. El programa da vuelta una carta de cada mazo y las compara.

## La regla de los tres meses

Un pago **cuenta** si es de los últimos tres meses. Por ejemplo, si el programa se corre en **noviembre**:

| Último pago | ¿Cuenta? |
|---|---|
| Octubre, septiembre o agosto | Sí |
| Julio o antes | No, es viejo |

## Las cuatro situaciones posibles

### 1. El empleador pagó

*María trabaja en la Panadería Sol, y la panadería pagó por ella en septiembre.*

- Si es su **empleador principal**, María queda **con cobertura**, aunque antes estuviera "sin aportes". Su familia queda igual que ella.
- Si es un empleador **secundario**, pasa algo parecido, pero el programa sigue otras reglas según el tipo de empleador.
- Además, el programa anota "María pagó por última vez en septiembre" en una libreta aparte (ver "Las dos libretas").

### 2. El empleador no pagó

*Juan trabaja en el Taller Norte, y el taller no pagó nada desde mayo.*

Juan pasa a **"sin aportes"**, y su familia con él, **salvo que**:

- según la libreta de últimos pagos, Juan aportó hace poco por **otro** empleador;
- esté en **período de gracia** (un plazo que todavía no venció);
- su empleador principal sea un caso especial: jubilados, personal doméstico, monotributo, desempleo o provisorios;
- el vínculo con ese empleador sea de un tipo que el programa nunca pasa a "sin aportes".

Si la empresa tiene un **convenio de pago de deuda** con la obra social, Juan pasa a un código distinto de "sin aportes", que deja constancia de eso.

### 3. Aparece una empresa nueva

*Ana trabajaba en el Bazar Centro, pero AFIP informa que ahora la Ferretería Sur paga por ella.*

- El programa **anota** que Ana trabaja en la Ferretería Sur.
- Si el pago es reciente, Ana queda **con cobertura**. Si es viejo, pasa a **"sin aportes"**.
- Lo hace **sin mirar qué cobertura tenía antes**: por ejemplo, también a un jubilado.

### 4. Aparece alguien que no estaba afiliado

*AFIP informa que la Ferretería Sur paga por Pedro, y Pedro no figura como afiliado.*

- Si el pago es reciente, el programa **lo afilia**.
- Si Pedro había sido afiliado antes, o familiar de un afiliado, **recupera sus datos viejos**.
- Si es nuevo de verdad, lo carga con lo poco que se sabe (el apellido sale de un archivo aparte y la fecha de nacimiento queda en 01/01/1900).
- Si el pago tiene justo tres meses (agosto, en una corrida de noviembre), lo afilia pero **ya sin cobertura**.

## La familia sigue al titular

En casi todos los casos, cuando el titular cambia, su familia cambia con él. Hay algunos familiares con situaciones especiales que **no se tocan** (códigos 30, 32, 50 y 52).

La excepción es el monotributo: ahí el programa cambia a **toda** la familia, especiales incluidos.

## Un caso que llama la atención: el monotributo

Si AFIP informa a alguien que se paga a sí mismo y **está al día** con el monotributo, el programa lo pasa a **"sin aportes"**, a él y a toda su familia. Parece al revés de lo esperable; se le consultó al área.

## A quién no toca

- Los afiliados marcados como "intocables".
- Los vínculos con códigos especiales (jubilados, doméstico, monotributo, desempleo, provisorios) y con ART.

**Pero** ese "no tocar" solo vale cuando el programa mira la lista A. Si en la lista B aparece un pago para esa misma persona, el programa lo trata como una empresa nueva y **le cambia la cobertura igual**.

## Las dos libretas

El programa usa dos archivos de apoyo, guardados aparte de la base de datos:

| Libreta | Para qué | Problema |
|---|---|---|
| **Libreta de últimos pagos** (`UltApo.tps`) | Anota la última vez que cada persona aportó, por cualquier empleador. Sirve para no sacarle la cobertura a quien dejó un trabajo pero sigue aportando por otro. | No se actualiza desde octubre de 2020. |
| **Señalador** (`ur.tps`) | Anota por qué persona iba, para seguir desde ahí si el programa se corta. | Nunca se borra solo. Desde 2020 el programa arranca siempre desde el final y no revisa a nadie. |

## Antes de correrlo hay que hacer tres tareas a mano

1. Pasar a la base de datos la información que manda AFIP.
2. Hacer una copia de esa información y borrar los pagos de más de seis meses.
3. Borrar el señalador.

El programa no controla que se hayan hecho. Si se olvida el paso 3, el programa no hace nada.

## Los problemas más importantes

1. **Nunca termina solo.** Cuando llega al final de la lista B se queda "pensando" para siempre y hay que cerrarlo a la fuerza. Las personas que quedaban al final no se revisan nunca.
2. **Desde 2020 no revisa a nadie**, porque nadie borra el señalador (tarea 3).
3. **Un error de cálculo** hace que, en algunos casos en que el pago es viejo, la persona no pierda la cobertura aunque debería.
4. **El resultado depende del número de CUIT de las empresas**, algo que no tiene nada que ver con el negocio. Por ejemplo, una empresa nueva a veces queda anotada y a veces no.
5. **Puede afiliar a alguien con los datos de otra persona** cuando recupera a un ex familiar.
6. **Cambia la cobertura de jubilados, intocables y otros casos especiales** cuando aparece un pago para ellos.
7. **No guarda la fecha del último pago** en la lista A; depende de otro proceso para eso.
8. **Si se corta en el medio**, puede quedar un titular cambiado y su familia no.

## Palabras que aparecen

| Palabra | Qué quiere decir |
|---|---|
| Titular | El afiliado que trabaja. |
| Familiar | Esposa, esposo, hijos u otros a cargo del titular. |
| CUIL | Número de la persona ante AFIP. |
| CUIT | Número de la empresa ante AFIP. |
| Aporte | Lo que la empresa paga a la obra social por cada empleado. |
| Empleador principal | La empresa por la que la persona está afiliada. |
| Situación de revista | Número que dice si la persona tiene cobertura y por qué (por ejemplo, 1 es "con aportes" y 20 es "sin aportes"). |
| Período de gracia | Plazo en el que la persona conserva la cobertura aunque no lleguen aportes. |
| AFIP | El organismo que informa qué empresa pagó por quién. |
