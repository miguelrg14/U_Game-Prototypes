# 16 · Parejas de fichas

Escena `TM_TileMatch` · código en `Project/Assets/16_TileMatch`.

## Idea

El género de solitario de fichas apiladas: se quitan parejas de fichas libres iguales hasta vaciar la mesa. La
disposición en pirámide escalonada y los cuarenta símbolos (ocho formas en cinco colores) son propios.

## Reglas (`TileBoard.cs`)

- 160 fichas en cuatro capas: 10 × 8, 8 × 6, 6 × 4 y 4 × 2, centradas. Cada tipo aparece cuatro veces.
- **Libre:** nada encima, y el vecino izquierdo o el derecho de su misma capa ya no está.
- Se quitan dos fichas libres del mismo tipo a la vez. También se puede deshacer y barajar.

## Repartos con solución garantizada

- **El reparto se hace al revés:**
  1. Con la pila llena y sin tipos, se eligen al azar dos fichas libres.
  2. Se les da el mismo tipo y se quitan.
  3. Se repite hasta vaciar la mesa.
- Jugar ese orden hacia delante vacía la mesa siempre: en cada paso las dos fichas estaban libres con exactamente
  esas fichas presentes. Ese orden se guarda en `MadeOrder` y los tests lo juegan.
- **Barajar** hace lo mismo con las fichas que quedan y sus tipos, así que la mesa sigue teniendo solución.

## Solucionador

- **Atajo:** cuando todas las fichas que quedan de un tipo están libres, quitarlas nunca es un error. Se juega como
  único movimiento.
- **Orden de las demás parejas:**
  1. Las que liberan más fichas nuevas.
  2. Las que más fichas sostienen: las de capas altas y las del lado largo de su fila.
- **Reinicios:** una búsqueda en profundidad larga se quedaba atascada bajo un error temprano y resolvía 8 de cada
  10 repartos. Ahora hace búsquedas cortas de 1.500 posiciones, cada una con un poco de azar en el orden y con
  memoria (hash de Zobrist) de los conjuntos de fichas ya vistos. Resuelve 10 de 10 en una fracción de segundo,
  casi siempre al primer intento.
- Trabaja sobre una copia en otro hilo; la mesa de la pantalla no se toca.

## Demo

- Clic en dos fichas libres iguales. Las bloqueadas se sombrean, y pulsar una que no está libre la marca en rojo.
- Pista (Tab), deshacer y barajar.
- Piloto automático: resuelve y juega pareja a pareja.

## Tests (`Prototypes.TileMatch.Tests`)

- 160 fichas con cuatro de cada tipo.
- La regla de ficha libre: extremo de fila, tapada, entre dos y con el vecino quitado.
- 20 repartos se vacían jugando el orden en que se hicieron.
- Solo emparejan fichas libres del mismo tipo.
- Deshacer devuelve el mismo hash.
- Barajar conserva los tipos y la mesa sigue teniendo solución.
- El solucionador vacía 10 de 10 repartos y deja la mesa como estaba.

## Idea tomada

El género de solitario de fichas (lista de ideas propia).
