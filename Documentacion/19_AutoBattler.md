# 19 · Auto Battler (tienda, fusiones y combate en hexágonos)

Escena `AB_AutoBattler` · código en `Project/Assets/19_AutoBattler`.

## Idea

Cada ronda tiene dos fases. En la tienda se compran unidades de un fondo compartido con el rival, se fusionan
copias y se colocan en la mitad propia de un tablero hexagonal. Después los dos tableros pelean solos. Quien pierde
la ronda pierde vida según las unidades rivales que quedan en pie. Las doce unidades y sus cuatro rasgos son propios
de la demo.

## Unidades y rasgos (`Units.cs`)

- **Doce unidades en tres costes** (Pebble, Cinder, Dart, Moss · Bastion, Wisp, Flint, Lantern · Colossus, Pyre,
  Gale, Oracle). Cada una tiene dos rasgos, vida, daño, segundos por golpe, armadura, alcance, maná y una habilidad.
- **Habilidades:**
  - escudo;
  - bola de fuego al objetivo y sus vecinos;
  - ráfaga de tres golpes;
  - curar al aliado más herido;
  - aturdir;
  - terremoto alrededor que también aturde un momento.
- **Rasgos:** Guard (armadura), Blaze (los golpes queman un % de la vida del objetivo), Swift (más velocidad de
  ataque) y Arcane (empiezan con maná).
  - Cuentan las unidades **distintas** en el tablero: dos copias de la misma no suman.
  - Se activan con 2 y se refuerzan con 4.
- **Estrellas:** tres copias iguales se funden en una de dos estrellas (×1,8) y tres de dos estrellas en una de
  tres (×3,2). La fusión se queda en la casilla del tablero si alguna copia estaba allí.
- **Tablero:** 7 × 8 hexágonos en filas desplazadas. La distancia se calcula pasando a coordenadas axiales.

## Economía (`Game.cs`)

- **Fondo compartido:** 18 copias de cada unidad de coste 1, 13 de coste 2 y 10 de coste 3. Comprar saca copias y
  vender las devuelve, así que las dos partes compiten por las mismas unidades.
- **Tienda:** cinco huecos. Primero se elige el coste según el nivel (a nivel 1 solo salen de coste 1; a nivel 8,
  20/40/40 %) y luego una unidad de ese coste según las copias que quedan.
- **Ingresos por ronda:** 5 de oro, más 1 por cada 10 ahorrados (hasta 5), más un extra por rachas de victorias o
  derrotas.
- **Gastos:**
  - refrescar la tienda: 2 de oro;
  - comprar 4 de experiencia: 4 de oro.
- **Nivel:** cada ronda da 2 de experiencia gratis. El nivel limita cuántas unidades caben en el tablero.
- **Banquillo:** ocho huecos. Con el banquillo lleno aún se puede comprar la copia que completa una fusión.

## Combate (`Combat.cs`)

- **Ritmo:** se simula en pasos fijos de 0,05 s, sin azar, así que el mismo tablero da siempre el mismo combate.
- **Movimiento:** cada unidad busca al enemigo más cercano. En caso de empate elige al de menos vida, y así el
  fuego se concentra sin pedirlo. Si no lo alcanza, da un paso por un camino libre más corto, calculado con una
  búsqueda en anchura desde el objetivo.
- **Golpes:** la armadura quita `armadura / (armadura + 100)` del daño.
- **Maná:** golpear da 10 de maná y recibir un golpe da 5. Con la barra llena la unidad lanza su habilidad.
- **Final:** gana el lado que quede en pie. A los 40 s es empate.

## La IA (`Brain.cs`)

- **Ahorro:** a partir de la ronda 4 guarda oro para cobrar intereses (10, 20… hasta 50). Si su vida baja de 35 lo
  gasta todo.
- **Compras:** prefiere las copias de lo que ya tiene, porque una fusión es el mayor salto de fuerza. Después, las
  unidades que completan un rasgo y luego las de más coste.
- **Nivel:** sube solo cuando el tablero ya está lleno y le sobra oro.
- **Colocación:** elige las piezas más fuertes que permite el nivel, favoreciendo los rasgos que llegan a 2 o 4.
  Pone las de cuerpo a cuerpo delante, ordenadas por vida, y las de distancia detrás.
- **Banquillo:** si se llena, vende lo que menos aporta.
- `RandomShopper` compra y coloca al azar. Sirve de referencia en los tests.

## Demo

- **Tienda:**
  - clic en una carta para comprar;
  - clic en una unidad y luego en un hexágono o hueco del banquillo para moverla o intercambiarla;
  - `S` vende, `D` refresca la tienda, `F` compra experiencia y `Espacio` empieza el combate.
- **Cartas:** muestran nombre, coste y rasgos. Brillan en dorado si comprarla completa una fusión.
- **Fichas:** el centro tiene el color del primer rasgo y el anillo el del segundo. El borde es blanco para lo
  propio y rojo para el rival. Las estrellas van debajo y las de distancia llevan un anillo interior.
- **Combate:** cada unidad muestra barras de vida, escudo y maná. Se ven los proyectiles, los destellos de
  habilidad, el aturdimiento y las muertes, con velocidad ajustable.
- **Panel:** vida, oro y próximos ingresos, nivel, rachas y rasgos activos.
- **Piloto automático (`P`):** la IA juega también por ti.

## Tests (`Prototypes.AutoBattler.Tests`)

- La distancia hexagonal coincide con una búsqueda en anchura por vecinos, entre todas las casillas.
- Tres copias se funden en dos estrellas, en la casilla del tablero.
- Nueve copias encadenan hasta tres estrellas.
- Con el banquillo lleno solo se puede comprar la copia que funde.
- Ingresos: intereses con tope y rachas.
- La tienda respeta las probabilidades por nivel, y el fondo compartido se agota.
- Los rasgos cuentan unidades distintas.
- La experiencia sube de nivel.
- El tablero no admite más unidades que el nivel, ni casillas del rival.
- Dos estrellas ganan a una, desde cualquier columna.
- Los combates son deterministas y terminan antes del límite.
- La IA gana al comprador aleatorio en al menos 17 de 20 partidas, alternando lados.

## Idea tomada

El género auto-battler (lista de ideas propia).
