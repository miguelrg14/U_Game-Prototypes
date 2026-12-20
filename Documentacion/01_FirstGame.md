# 01 · Primer juego completo

Escena `FG_FirstGame` · código en `Project/Assets/01_FirstGame`.

## Idea

Un juego pequeño pero terminado: pantalla de título, partida, fin de partida, volver a jugar y un récord que se
guarda. Caen bloques y el jugador se mueve por el suelo para esquivarlos. La idea viene de las series de Lague
en las que hace su primer juego; el diseño, las reglas y el código son míos.

## Reglas separadas de la escena

`DodgeGame` es C# puro: no sabe nada de Unity salvo `Vector2` y `Rect`.

- **Paso fijo** de 1/120 s, con acumulador en el MonoBehaviour. El resultado no depende de los FPS.
- **Semilla**: el azar sale de un `System.Random` propio. Con la misma semilla y las mismas entradas, la
  partida es idéntica, así que los tests pueden jugarla.
- **Récord** detrás de `IScoreStore`: en el juego, `PlayerPrefs`; en los tests, memoria.
- **Eventos** (`Landed`, `NearMiss`) para los efectos: partículas, el texto "close! +15", el temblor al perder.
  Las reglas no dibujan nada.

## Dificultad

`d = 1 − e^(−t / 15 s)`: sube rápido al principio y se aplana hacia el minuto.

| | Inicio | Límite |
|---|--------|--------|
| Un bloque cada | 0,75 s | 0,16 s |
| Velocidad de caída | 5 m/s | 13 m/s |

Cada bloque varía ±30 % el intervalo y ±15 % la velocidad. Los más rápidos se pintan más rojos.

## Puntuación

Décimas de segundo vividas, más 5 por bloque esquivado y 15 por cuasi-fallo (pasar a menos de 25 cm).

## Bot

Prueba 65 posiciones del suelo. Cada una cuesta según los bloques que van a caer encima en el próximo segundo,
y según los que cruzan el camino hasta ella antes de llegar. Va a la más barata. Sirve de modo demo y para
medir la dificultad con 10 semillas:

| | Tiempo |
|---|--------|
| Quieto | 5,8 s (media) |
| Bot | 37 s (mediana; 27–46 s) |

Es jugable, pero a dificultad máxima hasta el bot pierde. El botón "Measure: 20 bot games" repite la medida en
el juego.

## Color en espacio lineal

El proyecto usa espacio de color lineal y `ShapeBatch` pasaba los colores de vértice tal cual, así que salían
lavados y un alfa de 0,04 se veía mucho más claro. Ahora `ShapeBatch` convierte el color a lineal (el alfa no)
cuando el proyecto es lineal.

## Tests (`Prototypes.FirstGame.Tests`)

- Misma semilla y entradas: misma partida; otra semilla, otra partida.
- El intervalo solo baja y la velocidad solo sube, hasta sus límites.
- Un bloque encima acaba la partida; uno a 10 cm cuenta como esquivado y cuasi-fallo; uno lejos solo como esquivado.
- El récord se guarda, una partida peor no lo baja y un juego nuevo lo lee.
- Quieto pierde en menos de 20 s, el bot dura más de 4 veces eso, y el bot también pierde antes de 10 minutos.

## Idea tomada

Sebastian Lague, *Create a Game* (`R09`) y *Our First Game* (`R26`).
