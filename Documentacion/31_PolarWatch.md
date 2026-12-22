# 31 · Polar Watch (vigilancia nocturna)

Escena `PW_PolarWatch` · código en `Project/Assets/31_PolarWatch`, sobre la base común `_Shared/Scripts/World`.

## Idea

El género de pasar la noche en una silla mirando cámaras. Del género se toma la mecánica (cámaras, puertas, energía que no
llega); el sitio, las criaturas y el mapa son propios. La vuelta de tuerca: **cada criatura sigue un solo sentido**, así que
cerrar la puerta es la respuesta cara y siempre hay otra barata si sabes quién ha venido.

| Criatura | Qué sigue | Respuesta barata |
|---|---|---|
| Rime | Se mueve solo cuando nadie la mira | Ninguna: compuerta, y dejar de mirar para que se vaya |
| Lantern | La lámpara encendida más cercana, y la rompe | Encender una lámpara lejos |
| Echo | El último ruido fuerte | Hablar por un altavoz lejos |
| Thaw | El calor | Apagar la calefacción un rato |

## Las reglas (`Watch.cs`)

- **Generador**: mesa 1, pantalla 1, cada lámpara 1, calefacción 2, cada compuerta 2. Más de 6 durante 2 s y salta: 5 s sin nada,
  y todas las compuertas abiertas. Tres compuertas suman 7 con la mesa, así que encerrarse nunca vale.
- **Combustible**: baja según la carga. Llega al amanecer con una carga media de unos 4,6.
- **Frío**: sin calefacción la temperatura baja hasta −20 °C y ahí se pierde la noche. Pero el calor trae a Thaw.
- **Compuertas**: al cerrarse dan un golpe que Echo oye. Lo que espera en una compuerta entra a los 6 s si está abierta; si está
  cerrada, se rinde y vuelve a su guarida.

## La estación (`Station.cs`)

Un grafo de 11 salas para las reglas y un mundo de columnas para la vista. Los caminos entre salas se calculan una vez con la
búsqueda de `Columns` y las criaturas los recorren de verdad, así que se las ve pasar por los pasillos.

## El piloto automático (`Keeper.cs`)

Juega con lo que tiene una persona: la imagen de la cámara elegida y los arañazos. Nunca lee dónde está una criatura si la
pantalla no la enseña. Mira quién araña, da la respuesta barata, y si a los 3 s sigue ahí cierra.

Medido en 40 noches por nivel:

| Noche | Sabe qué quiere cada una | Solo cierra donde arañan |
|---|---|---|
| 1 | 40/40 | 20/40 |
| 2 | 35/40 | 6/40 |
| 3 | 40/40 | 0/40 |
| 4 | 40/40 | 0/40 |
| 5 | 40/40 | 0/40 |

## Lo que salió al ajustarlo

- Al principio el piloto perdía casi siempre. La causa más tonta: cerraba la compuerta a Rime y **seguía mirándola**, así que Rime
  no se movía nunca, tampoco para irse. Es la regla funcionando, y ahora es el truco que hay que aprender.
- Con dos criaturas en la misma compuerta, al irse una se daba la alarma por terminada y la otra entraba. Ahora la que queda
  sigue arañando.
- Cerrar, encender una lámpara y tener la calefacción puesta hacía saltar el generador en el peor momento. El piloto mira
  ahora si cabe, y apaga antes lo que menos falta hace.
- **Ruido en las paredes**: algunas losas del sombreador común salían con grano fino. El tipo de dibujo llega interpolado como
  1,9999 o 2,0001 y entraba en un hash, que cambiaba de píxel a píxel. Se redondea; mejora también las demos 28 a 30.

## Controles

| Acción | Tecla |
|---|---|
| Compuertas oeste, norte, este | A, W, D |
| Calefacción · pantalla | Q · Espacio |
| Cámara | 1 a 0, o pulsar en el mapa |
| Lámpara · altavoz (en la pantalla) | L · F |
| Piloto · dónde están · otra vez · noche siguiente | P · M · Intro · N |
