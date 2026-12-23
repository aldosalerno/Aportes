# Jubilados (proceso 017): titulares que entran sin ser jubilados principales

FATSA - OSPSA - Área de Sistemas · 23/12/2026

## La consulta

En la simulación del proceso Jubilados aparecen dos titulares que **no tienen como afiliación principal la de jubilados** (CUIT 99-00000008-2), pero igual figuran en el proceso:

- CUIL 20-06658663-5
- CUIL 20-11264542-0

La pregunta es si entran porque vienen en el archivo de cápitas y el proceso les crea la afiliación como jubilado.

## La respuesta

**Sí.** Entran porque vienen en el archivo de cápitas o en el de judicializados. El proceso revisa a todos los titulares que manda ANSES, sean o no jubilados principales. Que entren estos titulares no es un cambio: el sistema anterior también los revisaba.

## Cómo elige el proceso a quién revisar

La actualización hace dos vueltas sobre lo cargado para el período: las cápitas y, si se cargaron, los judicializados.

| Vuelta | A quiénes revisa | Qué les hace |
|---|---|---|
| **Primera** | Solo a quienes tienen como afiliación principal la de jubilados y **no figuran como titulares en lo cargado**. | Los deja en situación **20** (sin aportes). |
| **Segunda** | A **todos los titulares que figuran en lo cargado**, tengan o no la afiliación de jubilados. | Los deja en **1** (activo) si cobran cápita, o en **20** si la cápita es cero. |

En ninguna de las dos vueltas toca a los titulares dados de baja (situación 100 o más), a los que están en situación 30, 32, 50 o 52, ni a quienes no están dados de alta como titulares.

Los dos casos de la consulta entran por la **segunda vuelta**.

## Qué pasa con su afiliación como jubilado

En la segunda vuelta, además de la situación, el proceso revisa la afiliación como jubilado de cada titular:

| Si el titular… | El proceso… |
|---|---|
| ya tiene la afiliación como jubilado, aunque no sea la principal | le anota como último aporte el período de la cápita. |
| no tiene la afiliación como jubilado | se la **crea** en la filial 01.00, con el período de la cápita como último aporte. Si ya tiene otra afiliación principal, la nueva queda como **no principal** y su empleador principal no cambia. Si no tiene ninguna principal, la nueva queda como principal. |

La única diferencia con el sistema anterior está en la afiliación que se crea: antes se le anotaba como último aporte el mes en que se corría el proceso; ahora, el período de la cápita.

## En cuál de los dos casos están estos titulares

Mientras el proceso simule, esto **no se ve**: ni en la pantalla ni en el Excel se informa a quién se le anotaría el último aporte o se le crearía la afiliación. Para saberlo, Sistemas lo consulta en la base de datos y le informa al área el resultado de cada uno de los dos titulares.

## Para que el área decida

Hay una situación que conviene revisar. Supongamos un titular que tiene como principal a un **empleador en actividad** y que viene en el archivo de cápitas con **importe cero**. El proceso lo deja en **20** (sin aportes), aunque ese empleador le esté aportando.

El sistema anterior hacía lo mismo. La pregunta para el área es:

> ¿Se mantiene así, o a quien tiene otro empleador principal no hay que pasarlo a 20 por venir con cápita cero en el archivo de jubilados?

Si el área decide cambiarlo, se ajusta el proceso antes de que deje de simular.

## Preguntas frecuentes

**¿Al crearle la afiliación como jubilado, el titular cambia de filial?**
No. Si ya tiene otra afiliación principal, esa sigue siendo la principal y su filial no cambia.

**¿Puede aparecer en la simulación alguien que nunca fue jubilado?**
Sí, si viene en el archivo de cápitas o en el de judicializados del período. El proceso toma como dato lo que manda ANSES.

**¿La simulación ya grabó algo?**
No. Mientras simule, el proceso no graba nada en la base de datos.
