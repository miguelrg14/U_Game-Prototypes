# 10 · Asedio de la colmena (shooter de pantalla fija)

Escena `HS_HiveSiege` · código en `Project/Assets/10_HiveSiege`.

## Idea

El género de shooter de pantalla fija con un enjambre que marcha. Tema propio: escarabajos de noche, muros de cera y
una reina que cruza por arriba.

## Reglas

- **La marcha:**
  - 11 × 5 escarabajos avanzan un paso de 0,3 m cada vez.
  - Al llegar a un muro bajan 0,6 m y giran.
  - La espera entre pasos es proporcional a los que quedan: de 550 ms con el enjambre entero a 50 ms con uno
    solo, once veces más rápido.
- **Esporas:** las suelta el escarabajo más bajo de una columna; la mitad caen sobre la columna del jugador.
- **Un solo disparo en el aire.** Fallar cuesta tiempo.
- **Muros de cera:** 8 × 4 celdas en arco. Cada impacto, propio o enemigo, quita una celda. Los escarabajos se comen
  los muros al llegar a ellos.
- **Reina:** cruza cada 20–30 s. Vale más según cuántos disparos se llevan: 300 en el 15.º, 200 en el 7.º de cada
  15.
- Se pierde con tres impactos o si el enjambre llega al suelo. Cada oleada empieza una fila más abajo.

## Bot

- Para cada posición, mira dónde caerá cada espora al llegar a su altura y si se cruzaría bajo ella en el camino.
- Dispara donde estará el escarabajo cuando llegue la bala: cuenta los pasos que dará el enjambre durante el vuelo.
- Sin esa anticipación perdía contra los últimos escarabajos, que van demasiado rápido.

## Tests (`Prototypes.HiveSiege.Tests`)

- La marcha acelera al quedar menos.
- El enjambre baja y gira en el muro sin salirse.
- Solo un disparo a la vez.
- El disparo mata al más bajo de su columna y puntúa.
- Cada impacto quita una celda de muro.
- Tres esporas acaban la partida, y el enjambre gana al llegar al suelo.
- La reina vale lo que dice la cuenta de disparos.
- El bot limpia dos oleadas con tres semillas.

## Idea tomada

El género de shooter de pantalla fija (lista de ideas propia).
