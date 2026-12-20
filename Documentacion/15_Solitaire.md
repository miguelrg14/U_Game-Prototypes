# 15 · Solitario

Escena `SO_Solitaire` · código en `Project/Assets/15_Solitaire`.

## Idea

El solitario de siete columnas, un juego de cartas de dominio público, con un solucionador que busca la partida
entera. Las cartas y los palos están dibujados con formas propias.

## Reglas (`Klondike.cs`)

- **Columnas:** se construye hacia abajo alternando colores. Una columna vacía solo admite un rey.
- **Casas:** se construye hacia arriba por palo, desde el as.
- **Mazo:** se roban 1 o 3 cartas al descarte. Al agotarse, el descarte se da la vuelta y las cartas vuelven a salir
  en el mismo orden.
- **Cartas:** números 0–51 (`palo = c / 13`, `valor = c % 13 + 1`). Cada columna guarda cuántas cartas tiene boca
  abajo.
- **Deshacer exacto:** `Apply` devuelve el movimiento con lo que cambió (si giró una carta, cuántas robó, si dio la
  vuelta al mazo, a qué casa fue). `Undo` lo revierte en el sitio. Eso sirve para el botón de deshacer y para que el
  solucionador recorra cientos de miles de posiciones sin copiar la mesa.

## Solucionador (`Solver.cs`)

- **Búsqueda en profundidad** con un conjunto de hashes (FNV-1a) de las posiciones vistas, así que nunca busca dos
  veces la misma.
- **Lo que mantiene el árbol pequeño:**
  - **Cartas seguras:** una carta puede ir a casa sin riesgo cuando las dos casas del otro color van como mucho un
    valor por detrás. Ninguna carta podría necesitarla para construir encima. Ese movimiento se juega solo, sin
    alternativas.
  - **Escaleras:** solo se mueven para girar una carta, vaciar una columna o dejar ir a casa la de encima.
  - Un rey que ya está al fondo de una columna nunca se mueve a otra vacía, y todas las columnas vacías cuentan
    como una.
  - **Orden:** primero lo que gira cartas en la columna con más tapadas, luego el descarte, luego robar, y en último
    lugar devolver cartas de casa.
- Se rinde tras un número de posiciones ajustable. Robando de una en una gana más de la mitad de las partidas en
  menos de un segundo; robando de tres en tres, bastantes menos.

## Demo

- **Clic en una carta:** va a casa si puede. Si no, va a una columna con cartas, y solo a una vacía si no cabe en
  otra.
- **Animación:** las cartas se deslizan a su sitio y las que viajan se dibujan encima.
- **Pista (Tab):** busca desde la posición actual y marca el primer movimiento de la solución.
- **Piloto automático:** juega la solución entera. Si no la encuentra, pasa a otra partida.

## Tests (`Prototypes.Solitaire.Tests`)

- El reparto usa las 52 cartas una vez, con 24 en el mazo y una boca arriba por columna.
- Reglas de las columnas y de las casas.
- Mover una escalera gira la carta de debajo.
- Robar de tres en tres, y el mazo vuelve exactamente igual.
- 300 movimientos al azar se deshacen exactamente, comparando hashes.
- La regla de las cartas seguras.
- El solucionador gana al menos 12 de 20 partidas, y su solución, jugada desde el reparto, gana de verdad.

## Idea tomada

Solitario y juegos de cartas (lista de ideas propia).
