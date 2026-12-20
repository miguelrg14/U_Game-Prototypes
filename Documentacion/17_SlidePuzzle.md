# 17 · Puzle deslizante

Escena `SP_SlidePuzzle` · código en `Project/Assets/17_SlidePuzzle`.

## Idea

El puzle clásico de fichas que se deslizan por un hueco, de 3 × 3 a 5 × 5, con un buscador del camino más corto.
Cada ficha tiene el color de su sitio en un degradado, así que la bandeja resuelta forma una imagen continua.

## Reglas (`SlideBoard.cs`)

- **Movimientos:**
  - Clic en una ficha en la fila o columna del hueco: se desliza toda la línea.
  - Flechas: empujan una ficha hacia el hueco.
- **Solo la mitad de las posiciones tienen solución.** Se cuentan las parejas de fichas desordenadas
  (inversiones):
  - en anchura impar, cada movimiento conserva la paridad;
  - en anchura par, la paridad cambia cada vez que el hueco cambia de fila. Paridad más fila del hueco decide.
- **Bandeja al azar:** se baraja todo y, si sale sin solución, se intercambian dos fichas. Eso cambia la paridad.

## Estimación

- **Distancia Manhattan:** filas más columnas que separan cada ficha de su sitio.
- **Conflictos lineales:** dos fichas en su fila (o columna) de destino pero en orden inverso. Una tiene que salir y
  volver: dos movimientos que Manhattan no cuenta.
  - Por línea se cuenta el mínimo de fichas a sacar: longitud menos la subsecuencia creciente más larga, por dos.
  - Usa dos búferes reutilizados, porque se llama en cada nodo. La versión que creaba listas hacía la búsqueda
    lentísima.
- **Nunca se pasa.** Un test lo comprueba contra las distancias exactas de las 181.440 posiciones de 3 × 3,
  obtenidas con una búsqueda en anchura desde la resuelta.

## Búsqueda (IDA*)

- Búsquedas en profundidad con un límite creciente sobre movimientos hechos más estimación de los que faltan. Nunca
  se deshace el movimiento anterior.
- Con la estimación exacta por debajo, la primera solución es una de las más cortas. Las posiciones más difíciles
  de 3 × 3 salen en 31 movimientos.
- **Peso:** multiplicar la estimación por 1,6 confía más en ella. Ya no garantiza la más corta, pero resuelve un
  4 × 4 cualquiera en milisegundos.
- **La demo** busca la más corta siempre en 3 × 3. En 4 × 4 la busca con un presupuesto de 600.000 posiciones y, si
  no le llega, usa la versión con peso. En 5 × 5 usa directamente peso 2,2.
- Corre en otro hilo. Las respuestas para una bandeja anterior se descartan.

## Tests (`Prototypes.SlidePuzzle.Tests`)

- Intercambiar dos fichas no tiene solución.
- La paridad se mantiene con movimientos al azar en 2 × 2 a 5 × 5.
- Las bandejas al azar tienen solución.
- El clic desliza la línea entera.
- Un conflicto lineal suma 2.
- La estimación nunca supera la distancia real, y el buscador da la más corta (comparado con la búsqueda en
  anchura).
- La posición más difícil de 3 × 3 sale en 31.
- Un 4 × 4 mezclado con 40 movimientos se resuelve en 40 o menos.
- La versión con peso resuelve un 4 × 4 cualquiera.

## Idea tomada

El puzle deslizante clásico (lista de ideas propia: «juego de puzle de mesa»).
