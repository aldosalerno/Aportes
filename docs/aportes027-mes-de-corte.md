# Monotributistas (proceso 027): el mes de corte

FATSA - OSPSA - Área de Sistemas · 16/12/2026

Este informe responde a la decisión del área sobre el **mes de corte** del proceso de monotributistas: *"hay que parametrizarlo; la regla debería ser mes en curso menos 1"*. Cuenta cómo funciona hoy, qué cambia con la regla nueva y qué hay que hacer para aplicarla.

## En una frase

**Todavía no está aplicado.** Hoy el proceso 027 calcula el mes de corte como "hoy menos 30 días", y no se puede cambiar desde la pantalla.

## Para qué sirve el mes de corte

El proceso revisa a cada monotributista mes por mes, desde que ingresó hasta el **mes de corte**. Si falta el pago de **algún** mes de ese tramo, el titular y su familia pasan a **41 (sin cobertura)**. Si están todos los pagos, el titular queda en **40 (con cobertura)** y, en general, su familia también.

O sea, el mes de corte es **el último mes al que se le exige el pago**.

## Cómo lo calcula hoy

Toma la fecha del día en que se corre, le resta 30 días y se queda con el mes de la fecha que resulta.

Casi siempre da el mes anterior, pero no siempre:

| Si se corre el… | Regla actual (hoy menos 30 días) | Regla nueva (mes en curso menos 1) |
|---|---|---|
| 16/12/2026 | noviembre 2026 | noviembre 2026 |
| 30/12/2026 | noviembre 2026 | noviembre 2026 |
| **31/12/2026** | **diciembre 2026** | noviembre 2026 |
| **31/01/2027** | **enero 2027** | diciembre 2026 |
| **01/03/2027** | **enero 2027** | febrero 2027 |
| **02/03/2027** | **enero 2027** | febrero 2027 |
| 03/03/2027 | febrero 2027 | febrero 2027 |

Las diferencias aparecen en dos momentos del año:

- **El día 31 de los meses que lo tienen** (enero, marzo, mayo, julio, agosto, octubre y diciembre). La regla actual exige el pago **del mes en curso**, que todavía no terminó y casi seguro no está cargado.
- **El 1 y el 2 de marzo** (en los años bisiestos, solo el 1), porque febrero es corto. La regla actual **no exige febrero**: se queda en enero.

### Dos ejemplos (inventados)

**Laura** pagó todos los meses hasta noviembre de 2026. Si el proceso se corre el **31/12/2026**:

- con la regla actual se le exige diciembre, que no puede estar pagado todavía, y **pasa a 41**;
- con la regla nueva se le exige hasta noviembre y **sigue en 40**.

**Martín** pagó hasta enero de 2027 y no pagó febrero. Si el proceso se corre el **02/03/2027**:

- con la regla actual no se le exige febrero y **sigue en 40**;
- con la regla nueva se le exige febrero y **pasa a 41**.

## Lo que hay que hacer

Los pasos 2 y 3 dependen de lo que el área decida en la sección siguiente. Acá se describen según la propuesta de Sistemas.

1. **Cambiar el cálculo.** Si no se indica nada, el mes de corte pasa a ser el **mes anterior al de la corrida**, sea el día que sea.
2. **Que se pueda elegir el mes.** Agregar a la pantalla del proceso 027 el dato **"Período de corte"** (año y mes juntos, por ejemplo `202611`), con el mismo nombre que ya tiene en el proceso de Adherentes (009). Si se deja vacío, se usa el mes anterior.
3. **Controlar el mes que se escribe.** No aceptar el mes en curso ni uno posterior. Aceptar cualquier mes anterior.
4. **Dejarlo a la vista.** El resultado que se muestra al terminar y la planilla Excel van a indicar qué período de corte se usó.
5. **Probar.** Correr el proceso en simulación con los días de la tabla de arriba y controlar que cada uno dé el mes de la columna "Regla nueva". También correr con un período de corte escrito a mano.
6. **Actualizar la documentación** del proceso.

### Qué pasa mientras tanto

En la versión web, el 027 **solo simula**: muestra qué cambiaría, pero no modifica a ningún afiliado. Los cambios de verdad se siguen haciendo con la regla "hoy menos 30 días". La regla nueva va a regir para los cambios de verdad cuando el proceso 027 de la versión web deje de simular.

## Lo que falta decidir

| Tema | Pregunta | Propuesta del Área de Sistemas |
|---|---|---|
| Dónde se elige el mes | ¿Lo elige quien corre el proceso, en la pantalla de cada corrida? ¿O queda fijo y solo lo cambia Sistemas? | **En la pantalla**, como en Adherentes (009). Viene vacío y vacío quiere decir "mes anterior". |
| Mes en curso o posterior | ¿Se puede elegir el mes en curso o uno posterior? Si se elige, casi todos pasarían a 41 porque esos pagos todavía no llegaron. | **No permitirlo**: el mes más reciente que se acepta es el mes anterior. |
| Meses viejos | ¿Se puede elegir un mes anterior, por ejemplo para repetir una corrida que salió mal? | **Sí**, sin límite. |

Las respuestas se envían al Área de Sistemas. Con ellas se hace el cambio.

## Preguntas frecuentes

**¿Esto ya cambia algo hoy?**
No. Es un cambio a hacer. Hasta que se haga, el proceso sigue con "hoy menos 30 días".

**¿Qué pasa si dejo vacío el período de corte?**
Se usa el mes anterior al de la corrida. Por ejemplo, si se corre en diciembre de 2026, el corte es noviembre de 2026.

**¿Por qué el 31 de diciembre pasaban a 41 personas que estaban al día?**
Porque la regla actual, ese día, exige el pago de diciembre, que todavía no terminó. Con la regla nueva eso deja de pasar.

**¿Con la regla nueva puede pasar a 41 alguien que antes quedaba en 40?**
Sí, a comienzos de marzo. La regla actual no exige febrero el 1 y el 2 de marzo, y la nueva sí lo exige. Es el caso de Martín.

**¿Puedo repetir una corrida de un mes pasado?**
Si el área acepta la propuesta, sí: se escribe ese mes en el período de corte.
