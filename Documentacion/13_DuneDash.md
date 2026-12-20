# 13 · Carrera en las dunas (corredor infinito)

Escena `DR_DuneDash` · código en `Project/Assets/13_DuneDash`.

## Idea

El género de corredor infinito de un botón: saltar y agacharse. Tema propio: un zorro en el desierto, rocas y
halcones, con ciclo de día y noche cada 700 m.

## Física

- **Gravedad:** 70 m/s². Mantener el salto la reduce a la mitad mientras sube:
  - un toque sube `v² / 2g` = 2,06 m;
  - mantenido sube 4,13 m y dura 0,83 s.
- **Abajo** en el aire hace caer rápido (140 m/s²). En el suelo agacha: 0,75 m de alto en vez de 1,4.
- **Velocidad:** de 8 a 20 m/s.
- **Obstáculos:**
  - rocas pequeñas: con un toque basta;
  - roca grande: hay que mantener;
  - halcón bajo: hay que saltar;
  - halcón medio: hay que agacharse;
  - halcón alto: se pasa por debajo sin hacer nada.
- **Huecos por tiempo:** ningún hueco es menor que un salto completo más 0,32 s de reacción, a la velocidad que
  tendrá el zorro al llegar. El juego acelera pero no se vuelve injusto.

## Bot

- Cada paso simula una copia un segundo por delante.
- Si seguir corriendo choca, prueba agacharse y después un salto mantenido, y espera al momento en que uno funcione.
- Solo salta a la desesperada en el último instante.
- Antes usaba la caída rápida en el aire, pero la simulación no la reproducía igual y se estrellaba en la primera
  roca. Fuera.

## Tests (`Prototypes.DuneDash.Tests`)

- Mantener salta más alto que un toque, a las alturas de la fórmula.
- El salto completo dura lo que dice su fórmula.
- Abajo en el aire cae antes.
- Agachado pasa bajo el halcón medio pero no bajo el bajo, y el alto pasa por encima.
- Ningún hueco es menor que el mínimo, y la velocidad sube.
- Chocar acaba la carrera.
- Nada empieza antes del primer salto.
- El bot corre tres minutos con tres semillas.

## Idea tomada

El género de corredor infinito (lista de ideas propia).
