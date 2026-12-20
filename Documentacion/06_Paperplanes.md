# 06 · Aviones de papel

Escena `PP_Paperplanes` · código en `Project/Assets/06_Paperplanes`.

## Idea

Parto de mi propio *Battle Paperplanes*, la práctica de ESNE que sigue en `Prototypes/06_Battle-Paperplanes`
tal como se hizo. Aquí lo reescribo desde cero como una demo más del proyecto. Es un shooter vertical en 2D
sobre un escritorio: un avión de papel contra oleadas de aviones enemigos que disparan.

## Oleadas

- Seis oleadas fijas, cada una con un tipo de enemigo, un número de aviones y un intervalo entre ellos.
- El generador es una máquina de estados:
  - **Contando:** 2 s de aviso con el nombre de la oleada.
  - **Generando:** un avión cada intervalo.
  - **Esperando:** hasta que todos los aviones de la oleada estén derribados o hayan escapado.
- El panel muestra el estado en cada momento.

## Enemigos

Cada trayectoria es una función cerrada `Path(tipo, x de salida, edad)`, así que no se acumula error.

| Tipo | Movimiento | Vida | Puntos |
|------|------------|------|--------|
| Planeador | Recto hacia abajo | 1 | 100 |
| Ondulante | Seno lateral mientras baja | 1 | 150 |
| Bombardero | Baja a 4,5 m y patrulla | 6 | 400 |

- Disparan a intervalos aleatorios entre 1,2 y 3 s.
- Los bombarderos apuntan al jugador y disparan al doble de ritmo.

## Jugador

- Tiene 3 vidas.
- Después de cada golpe es invulnerable 1,6 s.
- Dispara cada 0,16 s.

## Bot

- Prueba 11 movimientos y sigue cada uno 0,54 s hacia delante, contra cada disparo y cada trayectoria enemiga.
- Se queda con el más seguro.
- Desempata por estar debajo de un objetivo y a una altura cómoda.
- Gana la partida con las semillas 1, 2 y 3.

## Tests (`Prototypes.Paperplanes.Tests`)

- El generador saca exactamente los aviones de la oleada y espera a que se acaben.
- Un disparo derriba un planeador (100 puntos); un bombardero aguanta seis.
- Un golpe quita una vida y da invulnerabilidad; tres golpes acaban la partida.
- Los intervalos de disparo quedan dentro de su rango.
- La misma semilla repite la misma partida.
- El bot gana con tres semillas.

## Idea tomada

Mi *Battle Paperplanes* (ESNE). El juego completo al estilo Star Fox es un proyecto aparte.
