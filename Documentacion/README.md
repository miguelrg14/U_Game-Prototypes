# Documentación · Game Prototypes

Apuntes de estudio de cada demo: qué técnica es, de dónde sale, qué he hecho distinto y qué queda por hacer.

## Método de trabajo

1. Ver el vídeo o leer el artículo de referencia.
2. Leer el código original **solo como referencia** (los repos de Sebastian Lague están migrados en
   `Sebastian-Lague_Studies/My project/Assets/SebastianLague/Rxx_*`).
3. Cerrar el original y escribir la demo desde cero en este repo: núcleo en C# puro (`Scripts/Core`), un
   MonoBehaviour con `[DemoScene("Nombre")]` y tests EditMode que **midan** algo.
4. Añadir algo que el original no tenga y contarlo en el README.
5. Registrar la demo en `_Menu/Scripts/DemoCatalog.cs` y ejecutar **Lab → Rebuild scenes and build settings**.

## Hoja de ruta

| # | Demo | Referencia | Qué aporto yo |
|---|------|------------|---------------|
| 01 | Primer juego completo | Lague, *Create-a-Game* (`R09`), *Our-First-Game* (`R26`) | Bucle completo con semilla repetible, récord guardado, cuasi-fallos, un bot que mide la dificultad |
| 02 | Planeta diminuto | Ludum Dare 38 (`R20`) | Andar por círculos máximos con transporte paralelo, saltos con gravedad 1/r² (Verlet), cometas con aviso, bot |
| 03 | Tareas contra reloj | Lague, *Super-Chore-Man* (`R39`) | Casa propia, caminos BFS, cuatro políticas de planificación medidas |
| 04 | Plataformas 2.5D con espada | Lague, *Swordface2_5D* (`R40`) | Controlador por tiles, coyote time, ataque por fases, tres enemigos, recorrido generado y comprobado por un bot |
| 05 | Arcade submarino | Lague, *Swordfish* (`R41`) | Arrastre k·v + c·v² contra el agua, lastre, corriente, aire limitado, bot que vuelve a respirar |
| 06 | Aviones de papel | Mi *Battle Paperplanes* (ESNE) | Generador de oleadas como máquina de estados, trayectorias cerradas, bot que esquiva mirando medio segundo adelante |
| 07 | Carreras | Mi prototipo de carreras de *Unity-Lab* | Límite de agarre medido, progreso desenvuelto, IA que frena con √(v² + 2ad) y bigotes |
| 08 | Escaramuza RTS | Mi RTS de *Unity-Lab* | Cola de cosecha, matriz de visión con eventos, máquinas de estados por orden, comandante de IA |
| 09 | Vuelo de un botón | Género (lista de ideas) | Pulsación que fija la velocidad, huecos alcanzables, respiraderos, bot con búsqueda en árbol |
| 10 | Shooter de pantalla fija | Género (lista de ideas) | Marcha proporcional a los que quedan, muros por celdas, bot que anticipa el tiro |
| 11 | Bloques que caen | Género (lista de ideas) | Giros por rotación en caja, bolsa de siete, tabla de desplazamientos propia, bot con pesos ajustables |
| 12 | Pala y bola | Género (lista de ideas) | Ángulo por punto de contacto, subpasos sin atravesar, predicción plegada en paredes |
| 13 | Corredor infinito | Género (lista de ideas) | Salto mantenido, huecos por tiempo, bot que simula un segundo por delante |
| 14 | Ajedrez y damas | Reglas estándar (lista de ideas) | Todas las reglas, perft, alfa-beta con búsqueda de quietud, IA en otro hilo |
| 15 | Solitario de cartas | Juego de dominio público (lista de ideas) | Deshacer exacto, solucionador en profundidad con cartas seguras y hashes |
| 16 | Parejas de fichas apiladas | Género (lista de ideas) | Repartos hechos al revés, barajado con solución, solucionador con reinicios |
| 17 | Puzle deslizante | Clásico (lista de ideas) | Paridad de resolubilidad, IDA* con Manhattan y conflictos lineales, comparado con búsqueda en anchura |
| 18 | Base de novela visual | Género (lista de ideas) | Lenguaje de guion propio, escenario con ánimos, comprobador de caminos, guardar en una línea |
| 19 | Auto-battler | Género (lista de ideas) | Fondo compartido, fusiones en estrellas, rasgos, combate determinista en hexágonos, IA con ahorro |
| 20 | Tácticas por turnos | Género (lista de ideas) | Dijkstra con coste de terreno, cobertura, contraataques, IA con mapa de amenaza |
| 21 | Juego de lucha | Género (lista de ideas) | Frames de golpe, movimientos de dirección, alturas de guardia, combos, IA con tiempo de reacción |
| 22 | Corredor rítmico con tus canciones | Género (lista de ideas) | FFT propia, flujo espectral por bandas, tempo con peine de autocorrelación, recorrido desde la música |
| 23 | Cocina cooperativa | Género (lista de ideas) | Plan de tareas compartido con el jugador, reservas, rutas que evitan el destino de los demás |
| 24 | Carreras de karts | Género (lista de ideas) | Derrape con turbo por niveles, objetos según el puesto, proyección en perspectiva propia |
| 25 | Baloncesto callejero | Género (lista de ideas) | Tiro balístico exacto con error por momento, distancia y defensa; aro y tablero sólidos |
| 26 | Fútbol 5 | Género (lista de ideas) | Líneas de pase por tiempos de llegada, valor de cada opción, marcaje y mapa de espacios |
| 27 | Mundo de cubos | Género (lista de ideas) | Malla de caras unidas, luz de cielo y lámparas por inundación, cavar y construir |
| 28 | Aventura en tercera persona | Género (lista de ideas) | Ruinas con llaves siempre resolubles, cámara con brazo, combate por turnos de ataque, sombras sobre mapa de alturas |
| 29 | Terror en primera persona | Género (lista de ideas) | Mapa de probabilidad de la criatura, sonido por el camino andando, linterna con sombras, director de tensión |
| 30 | Disparos en primera persona | Género (lista de ideas) | Elección de cobertura por puntos, papeles en el grupo, retroceso que se aprende |
| 31 | Vigilancia nocturna | Género (lista de ideas) | Cuatro criaturas con un sentido cada una, generador con límite de carga, cámaras, piloto que solo sabe lo que ve |
| 32 | Defensa con torres | Género (lista de ideas) | Campo de distancias que las torres cambian, faro que se apunta, piloto que mide cada celda |
| 33 | Mazo que crece | Género (lista de ideas) | Cartas que cuestan tiempo, búsqueda en toda la mano, laboratorio para equilibrar |
| 34 | Gobernar con dos respuestas | Género (petición) | Historia en un texto con condiciones y promesas, ciudad con memoria, censo de formas de responder |
| 35 | Un minuto de saqueo y un refugio | Género (petición) | Ruta por búsqueda en haz, supervivencia por días, valor de cada cosa medido |
| 36 | Fuga con rutinas y guardias | Género (petición) | Horarios, conos de visión, planificador en espacio y tiempo, fabricar |
| 37 | Criaturas que evolucionan y se editan | Género (petición) | Selección natural, editor de criaturas, mallas y andares procedurales |
| 38 | Inventario de formas y comercio | Géneros de empaquetar y de comerciar | Reglas entre vecinos, equilibrio, recocido simulado, rutas entre tormentas |
| 39 | Constructor de casas habitadas | Género de simulación de vida | Muros en las aristas, objetos que anuncian lo que dan, diseño juzgado viviendo en él, luz por mapa del plano |
| 40 | Cubo de capas de colores | Kociemba; Lague (`R32`), solo la idea | Dos resolutores: el de personas por etapas y el de dos fases con tablas propias; niveles con el mínimo demostrado |
| 41 | Tarde de lluvia con tres niños | Vatavu y otros; French; Lague (`R13`), solo la idea | Juegos de manos con reglas propias, aire entre habitaciones, estática de una torre, niños con memoria y una carta que solo cuenta lo ocurrido |
| 42 | Acción en un planeta diminuto | Lague (`R44`), solo la idea del género | Gravedad con relieve, tiro que da la vuelta al planeta, resolutor de puntería que parte de la fórmula exacta y enemigos que lo usan |

> En 06–08 la idea de partida es mía, y de 09 en adelante sale de mi lista de géneros: se toma el género y la mecánica,
> nunca el nombre, los personajes, los niveles ni el aspecto de un juego concreto. Todas se reescriben desde cero, igual que las demás.
>
> Juegos propios: solo se toma la idea de partida, nunca arte, niveles ni nombres de los originales.

## Demos

- [01 · Primer juego completo](01_FirstGame.md)
- [02 · Planeta diminuto](02_TinyPlanet.md)
- [03 · Tareas contra reloj](03_ChoreRush.md)
- [04 · Plataformas con espada](04_BladePlatformer.md)
- [05 · Arcade submarino](05_DeepDive.md)
- [06 · Aviones de papel](06_Paperplanes.md)
- [07 · Carreras](07_Racing.md)
- [08 · Escaramuza](08_Skirmish.md)
- [09 · Corriente ascendente](09_Updraft.md)
- [10 · Asedio de la colmena](10_HiveSiege.md)
- [11 · Bloques que caen](11_Blockfall.md)
- [12 · Muro de cristal](12_Shatterwall.md)
- [13 · Carrera en las dunas](13_DuneDash.md)
- [14 · Juegos de tablero](14_BoardGames.md)
- [15 · Solitario](15_Solitaire.md)
- [16 · Parejas de fichas](16_TileMatch.md)
- [17 · Puzle deslizante](17_SlidePuzzle.md)
- [18 · Motor de historias](18_StoryEngine.md)
- [19 · Auto Battler](19_AutoBattler.md)
- [20 · Tácticas por turnos](20_GridTactics.md)
- [21 · Brawler](21_Brawler.md)
- [22 · Beat Runner](22_BeatRunner.md)
- [23 · Galley Rush](23_GalleyRush.md)
- [24 · Kart Racer](24_KartRacer.md)
- [25 · Hoops](25_Hoops.md)
- [26 · Five a Side](26_FiveASide.md)
- [27 · Voxel Sandbox](27_VoxelSandbox.md)
- [28 · Ruins Quest](28_RuinsQuest.md)
- [29 · Night Shift](29_NightShift.md)
- [30 · Arena Breach](30_ArenaBreach.md)
- [31 · Polar Watch](31_PolarWatch.md)
- [32 · Keep the Light](32_KeepTheLight.md)
- [33 · Borrowed Time](33_BorrowedTime.md)
- [34 · Yes, Speaker](34_YesSpeaker.md)
- [35 · High Water](35_HighWater.md)
- [36 · Late Checkout](36_LateCheckout.md)
- [37 · Five Firsts](37_FiveFirsts.md)
- [38 · Light Cargo](38_LightCargo.md)
- [39 · Home Made](39_HomeMade.md)
- [40 · Quarter Turn](40_QuarterTurn.md)
- [41 · Rainy Sunday](41_RainySunday.md)
- [42 · Long Way Round](42_LongWayRound.md)
