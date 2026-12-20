# 14 · Juegos de tablero (ajedrez y damas)

Escena `BG_BoardGames` · código en `Project/Assets/14_BoardGames`.

## Idea

Ajedrez y damas en el mismo tablero, contra una búsqueda alfa-beta o máquina contra máquina. Las reglas son las
estándar de cada juego (no pertenecen a nadie). Las piezas son figuras geométricas propias.

## Ajedrez (`Chess.cs`)

- Casillas 0–63 de a1 a h8. Cada pieza es un número: 1 peón … 6 rey, positivo para blancas.
- **Mover crea un tablero nuevo.** La búsqueda nunca tiene que deshacer nada: es más lento que deshacer, pero
  mucho más difícil de romper.
- **Generación en dos pasos:**
  1. Movimientos según cómo se mueve cada pieza.
  2. Se descartan los que dejan al propio rey atacado.
  Con eso las clavadas y los jaques salen solos.
- **¿Está atacada una casilla?** Se mira hacia fuera desde ella: un caballo atacante estaría a salto de caballo, una
  torre en línea recta sin nada en medio, etc.
- **Enroque:** el rey no puede salir de jaque, ni cruzar ni llegar a una casilla atacada. Mover o capturar en una
  esquina o en la casilla del rey quita el derecho correspondiente.
- **Al paso, promoción, mate, ahogado, regla de los 50 movimientos y material insuficiente.**
- **Perft:** cuenta todas las posiciones a N medias jugadas. Comparado con posiciones de prueba conocidas, revisa a
  la vez todas las reglas raras:
  - posición inicial: 20 / 400 / 8902;
  - «Kiwipete»: 48 / 2039.

## Búsqueda de ajedrez

- **Alfa-beta** hasta la profundidad elegida (1–4 medias jugadas).
- **Búsqueda de quietud:** en las hojas sigue solo con capturas hasta que el tablero se calma. Sin ella, la
  búsqueda se cortaría a mitad de un cambio y creería que ganó una torre que pierde a la jugada siguiente. Hay un
  test de un peón envenenado.
- **Orden:** primero las capturas, por víctima más valiosa y atacante más barato. Alfa-beta poda mucho más así.
- **Evaluación:**
  - material: 100 / 320 / 330 / 500 / 900;
  - caballos y alfiles centrados;
  - peones avanzados;
  - rey resguardado al principio y al centro cuando queda poco material.

## Damas (`Checkers.cs`)

- Reglas inglesas en las casillas oscuras de un 8 × 8:
  - el peón avanza en diagonal y la dama en las dos direcciones;
  - **capturar es obligatorio**;
  - un salto sigue mientras pueda, así que un movimiento puede comer varias piezas.
- Un peón que llega a la última fila corona y el movimiento termina ahí, aunque como dama pudiera seguir saltando.
- Sin movimientos se pierde. 80 movimientos sin captura ni avance de peón son tablas.
- **IA:** alfa-beta por movimientos completos que sigue más allá de la profundidad mientras haya captura
  obligatoria. Peón 100, dama 160, y un poco por avanzar, cubrir la fila de atrás o estar en el borde.

## Demo

- Clic en una pieza y en una casilla marcada. En damas, se rodean las piezas obligadas a capturar.
- Tab cambia de juego y Retroceso deshace la jugada propia y la de la máquina.
- La máquina piensa en un hilo aparte (`Task.Run`), así que la imagen no se congela. Si se deshace o se empieza
  otra partida mientras piensa, su respuesta se descarta.
- El panel muestra las posiciones evaluadas y el tiempo: al subir la profundidad crecen aproximadamente ×10 por
  media jugada.

## Tests (`Prototypes.BoardGames.Tests`)

- Perft de cuatro posiciones conocidas.
- FEN de ida y vuelta.
- El mate más rápido (mate del loco) y un ahogado.
- El enroque necesita un camino seguro.
- Al paso y promoción.
- Clavada.
- Tablas por material y por los 50 movimientos.
- La IA encuentra mate en uno, captura una dama gratis y no toma un peón envenenado.
- Damas:
  - siete aperturas;
  - captura doble obligatoria;
  - la coronación detiene el salto;
  - sin movimientos se pierde.
- Las dos IA ganan a jugadas al azar.

## Idea tomada

Ajedrez y damas con sus reglas estándar (lista de ideas propia).
