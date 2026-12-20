# 03 · Tareas contra reloj

Escena `CR_ChoreRush` · código en `Project/Assets/03_ChoreRush`.

## Idea

En *Super Chore Man* Lague hace un juego de tareas domésticas. Tomo solo eso: demasiadas tareas y poco tiempo.
La casa, las reglas y el código son míos, y le añado algo medible: qué estrategia de elegir tarea funciona.

## Reglas

- Casa de seis habitaciones (un plano en texto) con seis estaciones: fregadero, lavadora, plantas, cama, cubo,
  escritorio.
- Aparecen tareas en estaciones libres: plazo de 14–22 s y 1,5–3,5 s de trabajo. El intervalo baja de 5 s a
  1,6 s: `lerp(5, 1.6, 1 − e^(−t/90))`.
- El jugador camina (4,5 casillas/s) a la estación que elija, con un clic o con las teclas 1–6, y trabaja
  mientras esté encima.
- Una tarea caducada deja desorden; con 5 se acaba el día.

## Caminos

Al cargar la casa se hace una búsqueda en anchura desde cada estación. El camino desde cualquier casilla es
bajar por ese mapa de distancias. Cambiar de destino a mitad de camino parte de la casilla hacia la que ya se
iba, así el jugador siempre sigue las líneas de la cuadrícula.

## Políticas medidas

Cuando el jugador queda libre, una política elige la siguiente tarea:

| Política | Elige | Tareas por día (12 días) | Duración del día |
|----------|-------|--------------------------|------------------|
| Nearest | la de menos camino | 18,1 | 95 s |
| Deadline | la que caduca antes | 10,3 | 76 s |
| Slack | la de menos margen (plazo − ahora − camino − trabajo), saltando las perdidas | 14,9 | 91 s |
| Nearest\* | la más cercana de las que aún se pueden terminar | 18,3 | 95 s |

Esperaba que el margen ganara. No gana: el juego está sobrecargado a propósito (siempre hay más trabajo que
tiempo), y en sobrecarga lo que cuenta es el rendimiento. Ir a la que caduca antes es lo peor, porque son las que
están a punto de perderse y se pierden por el camino. El test fija el orden medido, no el que yo esperaba.

## Tests (`Prototypes.ChoreRush.Tests`)

- Todas las estaciones alcanzables; caminos tan largos como la distancia BFS, sin atravesar paredes y de casilla
  en casilla; las paredes alargan el camino respecto a la línea recta.
- Solo se trabaja encima de la estación; una tarea tarda el camino más su trabajo (±2 fotogramas).
- Quieto, se pierde con exactamente 5 desórdenes y ninguna tarea hecha.
- Cambiar de destino a mitad de camino: siempre sobre suelo y sobre la cuadrícula, y llega.
- La misma semilla juega el mismo día.
- Políticas: la más cercana hace más de 1,5 veces lo que la de plazo; margen supera a plazo; la más cercana
  viable no es peor que la más cercana.

## Idea tomada

Sebastian Lague, *Super Chore Man* (`R39`).
