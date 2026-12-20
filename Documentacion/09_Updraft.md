# 09 · Corriente ascendente (vuelo de un botón)

Escena `UD_Updraft` · código en `Project/Assets/09_Updraft`.

## Idea

El género de vuelo con un solo botón: cae por gravedad, cada pulsación sube. Tema propio: un farolillo de papel
entre cañas de bambú al atardecer, con respiraderos de aire caliente.

## Física

- Gravedad 26 m/s². Cada pulsación **fija** la velocidad hacia arriba en 7,5 m/s, no la suma, así que siempre
  sube lo mismo: `v² / 2g` = 1,08 m.
- El cielo es un techo blando: frena la subida pero no estrella.
- **Respiraderos:** bajo el centro de algunos huecos, el aire quita 15 m/s² de peso. El farolillo cae más despacio
  y el ritmo de pulsaciones cambia.

## Recorrido

- Puertas cada 5 m. El mundo acelera de 4 a 7 m/s y el hueco se cierra de 3,2 a 2,6 m.
- El centro de cada hueco está a menos de 2,6 m del anterior, así que siempre se puede alcanzar.

## Bot

- Búsqueda en árbol cada 0,075 s: cada rama decide pulsar o no al principio de su tramo, nueve tramos por delante.
- Cada rama vuela en una copia del juego. Una rama que se estrella se corta ahí, y un principio común se vuela una
  sola vez.
- Gana la rama más cerca del centro del siguiente hueco.
- Antes probé a lanzar los 2⁷ patrones enteros cada 0,12 s: se estrellaba entre las puertas 18 y 37. El árbol, más fino,
  pasa 40 puertas con todas las semillas.

## Tests (`Prototypes.Updraft.Tests`)

- Nada se mueve hasta la primera pulsación.
- Un aleteo sube `v² / 2g` (±4 cm).
- El suelo estrella y el techo no.
- Pasar por el hueco puntúa y rozar una caña estrella.
- El respiradero frena la caída exactamente `(g − lift)·t`.
- Los huecos se cierran, pero cada salto entre centros es alcanzable.
- La misma semilla da las mismas puertas.
- El bot pasa 40 puertas con tres semillas.

## Idea tomada

El género de vuelo con un botón (lista de ideas propia).
