# 40 · Quarter Turn

Escena `QT_QuarterTurn` · código en `Project/Assets/40_QuarterTurn`. La idea viene de un vídeo de Sebastian Lague; el código es propio.

## Idea

Un cubo de capas de colores que se gira con el ratón, una escalera de doce retos y dos que saben resolverlo: uno como lo aprenden las personas y otro que busca el camino más corto.

## El cubo (`Cube.cs`)

`Cube` es una lista de pegatinas para cualquier tamaño. Un giro se calcula llevando el sitio de cada pegatina a su nuevo lugar en el espacio, así que sirve para 2, 3, 4 y 5 capas sin tablas escritas a mano.

`Pieces` es el cubo de tres visto por piezas: qué esquina y qué arista hay en cada sitio y cómo están torcidas. Se lee de las pegatinas, también los 18 movimientos. Si las capas centrales se han movido, `Upright` recoloca el cubo por sus centros.

## La máquina (`Machine.cs`)

Búsqueda en dos fases de Kociemba:

1. Llevar el cubo a un estado desde el que bastan medias vueltas en los lados.
2. Terminar solo con esos movimientos.

El estado se reduce a unos pocos números (torsión, volteo, capa central, órdenes). Al empezar se calculan sus tablas de giro y cuatro tablas de distancia, unos cuatro millones de casillas, en menos de un segundo. En el navegador se reparte entre fotogramas.

La primera fase se alarga poco a poco. Eso da caminos cada vez más cortos y además **una prueba**: si todas las primeras fases de menos de *n* movimientos están vistas, no hay camino de menos de *n*. La prueba solo se afirma hasta once movimientos, porque la segunda fase se corta a diez.

## La persona (`Person.cs`)

Siete etapas: cruz blanca, esquinas blancas, capa central, cruz amarilla, cara amarilla, esquinas en su sitio y aristas en su sitio. La cruz se busca en sus 190.080 estados, así que siempre es la más corta. En las demás se prueban trucos conocidos desde los cuatro lados, de uno en uno y de dos en dos, y se elige el más corto que avanza sin romper lo anterior.

| | Movimientos de media | Peor caso medido |
|---|---|---|
| Persona | 95 | 146 en 400 cubos |
| Máquina | 20,5 | 22 en 40 cubos |

## La escalera (`Ladder.cs`)

Los retos de uno a ocho movimientos se generan al azar y se comprueban: si hay un camino más corto que el prometido, se descarta el cubo. Hay tres dibujos que hacer partiendo del cubo resuelto. El último es un cubo perdido, y el par es lo que tarda la persona. Con ayuda no hay estrellas. Una capa central cuenta como dos giros.

## Manejo

Al arrastrar una pegatina se comparan las dos direcciones que puede seguir, vistas en pantalla, con la del ratón. La capa va con el dedo y al soltar cae en el cuarto más cercano, teniendo en cuenta el impulso.

Las caras ocultas flotan detrás del cubo, como en un espejo.

## Aspecto

El shader dibuja un estudio de fotografía: las lámparas son rectángulos en la dirección reflejada, y por eso el plástico brilla sin mapas de entorno.

## Para hacer imágenes

`-qtRung N -qtFree TAMAÑO -qtMess SEMILLA -qtPlay N -qtFast N -qtTurn GRADOS -qtLab N -qtYaw -qtPitch -qtDo "R U" -qtStill`
