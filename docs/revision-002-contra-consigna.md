# Actualización de Aportes (proceso 002): revisión contra la consigna

FATSA - OSPSA - Área de Sistemas · 17/12/2026

Revisamos el proceso nuevo de **Actualización de Aportes**, punto por punto, contra la consigna que nos enviaron. Ya están aplicadas las respuestas del área a las consultas C1 a C13 del plan del 02/12/2026.

## En una frase

El proceso hace lo que pide la consigna en todos los casos de afiliados. **Falta un punto: la limpieza de la tabla DGIAA.** Al final hay dos consultas (D1 y D2) que necesitamos que respondan.

## Estado del proceso

- **Solo simula.** Arma el listado en Excel y no graba nada en la base.
- **Todavía no se probó contra la base real.** Esta revisión se hizo leyendo el programa y con pruebas automáticas de cada caso de la consigna. Las 191 pruebas dan bien.

## Lo que cumple

| Punto de la consigna | Cómo quedó |
|---|---|
| Aportes de empleadas domésticas | Se tomó la **segunda opción** de la consigna. Si en los aportes de AFIP el par CUIL/CUIT tiene concepto O02, ese aporte no cuenta y el proceso sigue buscando otro. No hace falta agregar columnas a Salida ni a DGIAA. |
| CUIT protegidos | Si el empleador principal es 99000000082 (jubilados), 99000000034 (monotributo), 99000000058 (adherentes), 99000000098 (domésticas) o 33637617449 (desempleo), el titular no se toca. |
| Aportes de una ART | No cuenta el aporte de un CUIT que está en PadronArt, y el proceso sigue buscando otro aporte vigente. |
| Intocables | No se toca al titular que tiene el CUIL en Intocables. Vale en la Parte 1 y en la Parte 2. |
| Aporte vigente | Un aporte está vigente si su período más 3 meses alcanza o supera el mes en curso. Los 3 meses son un dato configurable. Ejemplo: si se corre en noviembre de 2026, cuentan los aportes de agosto de 2026 en adelante. |
| Situaciones que no se tocan | Los titulares en 16, 17, 18, 19, 30, 32, 40, 41, 42, 44, 45, 50 y 52 no se modifican. |
| Situaciones mayores a 100 | No se tocan. El resumen informa cuántas hay, aunque no debería haber ninguna. |
| Fecha tope | Si el titular queda en 1, 2, 20 o 25, se le borra la fecha tope (C8). El proceso nunca deja a nadie en 40. |
| Familiares | Heredan la situación y la fecha tope del titular, salvo los que están en 30, 32, 50 y 52 (C5 y C8) o en 100 en adelante (ver D2). |
| Parte 1: casos 1A, 1B1, 1B2, 1C1 y 1C2 | Cada tabla de la consigna está aplicada, con las diferencias acordadas que se detallan más abajo (puntos 2 y 4). En el 1C1 solo con monotributo, la 21, la 25 y la 27 siguen las respuestas C6 y C7. |
| Parte 2: casos 2A y 2B | Solo para titulares en 2, 3, 25 o 27; el resto no se toca. Con aporte vigente de un empleador, pasa a 2. Sin él, pasa a 25. El monotributo no cuenta (C9). |
| Informe para verificar a mano | Los casos que la consigna manda verificar quedan marcados en el mismo listado. |
| Limpieza de Salida | Está preparada: copia completa de la Salida de AfiliacionesDB y borrado de los aportes de más de 10 años. Los períodos mal cargados no se borran: se informan (C12). Se corre en el paso siguiente. La Salida de DesarrolloDB no se toca. |

## Diferencias con el texto de la consigna, ya acordadas

Figuran en el plan del 02/12/2026 y el área no las objetó; la 3 la confirmó en la respuesta a C10.

1. **Busca los aportes en Salida, no en DGIAA.** DGIAA se actualiza a partir de Salida, así que en Salida están los mismos aportes.
2. **Varios empleadores con aporte vigente.** Según la consigna, el proceso busca siempre del período más nuevo al más viejo. En cambio, el proceso se queda con el empleador **inscripto en el padrón de establecimientos**, aunque su aporte no sea el más nuevo. Si ninguno está inscripto, se queda con el del aporte más nuevo.
   *Ejemplo: Ana, en situación 1, tiene un aporte de octubre del Bazar Centro (no inscripto) y uno de septiembre de la Ferretería Sur (inscripta). Los dos están vigentes. Ana sigue en 1 por la Ferretería Sur. Si se mirara solo el aporte más nuevo, pasaría a 20.*
3. **Dos empleadores principales (C10).** El titular no se toca y sale para verificar a mano.
4. **60 o 61 sin clase 11.** Sale para verificar a mano en todos los casos. Eso incluye 1B2 y 1C2, aunque en esos casos la consigna no lo pide.

## Lo que falta: limpieza de DGIAA

La consigna pide depurar **DGIAA y Salida** y dejar los últimos 10 años. Hoy solo se limpia Salida, porque el proceso nuevo ya no lee DGIAA. Pero otro proceso de Aportes sí la lee: *Actualiza ULT_Periodo Aporte* (023). Ver la consulta D1.

## Consultas

**D1. Limpieza de DGIAA.**
- Opción A: limpiar DGIAA igual que Salida, con una copia completa antes y borrando los aportes de más de 10 años.
- Opción B: no limpiar DGIAA.

Qué cambia para el 023: con la opción A, ya no podrá completar el último aporte de los vínculos cuyo aporte más nuevo tenga más de 10 años; los que ya lo tienen cargado no cambian. Con la opción B, DGIAA sigue creciendo sin límite.

Proponemos la **opción A**, porque es lo que pide la consigna. No borramos nada de DGIAA hasta tener su respuesta.

**D2. Situación 100.** La consigna dice que las situaciones **mayores a 100** no se tocan, pero no nombra la 100 justa. Solo importa para los familiares: un titular en 100 nunca entra al proceso, porque la 100 no está entre las situaciones de la Parte 1 ni de la Parte 2.
Lo entendimos así: un familiar en situación 100 no hereda la situación del titular, igual que los de más de 100.

## Qué sigue

| Paso | Quién |
|---|---|
| Responder D1 y D2 | Área |
| Limpieza de Salida (y de DGIAA, según D1) | Sistemas |
| Correr el proceso en simulación contra la base real y enviar el listado | Sistemas |
| Revisar el listado | Área |
| Definir los códigos con que el proceso firma sus cambios | Sistemas |
| Grabar de verdad, solo con el visto bueno del área | Sistemas y área |
