# 20 · Tácticas por turnos en cuadrícula

Escena `GT_GridTactics` · código en `Project/Assets/20_GridTactics`.

## Idea

Dos ejércitos pequeños (caballero, arquero, mago, clérigo y jinete, todos propios de la demo) se turnan en un mapa
aleatorio con llanuras, bosques, colinas, un río y rocas. En su turno, cada unidad se mueve una vez y luego ataca,
cura o espera. El rival lo controla una IA que puntúa cada casilla a la que puede llegar.

## Reglas (`Battle.cs`)

- **Movimiento:** cruzar llanura cuesta 1; bosque y colina, 2. El agua y la roca no se pueden cruzar.
  - Las casillas alcanzables salen de un Dijkstra limitado por el movimiento de la unidad.
  - Los enemigos cortan el paso. Los aliados se pueden atravesar, pero no se puede acabar encima de ellos.
- **Cobertura:** el bosque da +2 de defensa y la colina +1. Un arquero en una colina dispara una casilla más
  lejos.
- **Daño:** `ataque − (defensa + cobertura)`, con un mínimo de 1. La magia ignora la cobertura y la mitad de la
  armadura.
- **Contraataque:** si el objetivo sobrevive y el atacante está dentro de su alcance, devuelve el golpe. El arquero
  no dispara a una casilla pegada a él (alcance 2–3), así que un caballero no puede responderle.
- **Previsión:** `Predict` calcula el daño en los dos sentidos sin tocar nada. La usan la IA y el texto de la demo.
- **Mapa:**
  - grupos de bosque y colina, un río serpenteante con dos vados y algunas rocas;
  - las esquinas de salida quedan despejadas;
  - se repite hasta que todas las casillas libres estén conectadas.
- **Fin:** gana quien deja al otro sin unidades. En el turno 40 gana quien tenga más vida total.

## La IA (`Tactician.cs`)

- **Qué prueba:** para cada unidad que no ha actuado, todas las casillas alcanzables y todas las acciones desde
  cada una.
- **Cómo puntúa:**
  - suma el daño hecho, un extra por la peligrosidad del objetivo y un extra grande por eliminarlo;
  - resta el contraataque y penaliza mucho morir en él;
  - la casilla suma su cobertura;
  - resta el **mapa de amenaza**: cuánto daño enemigo puede llegar a esa casilla el turno siguiente (alcance de
    movimiento más alcance de ataque de cada enemigo);
  - resta la distancia por terreno hasta el enemigo más cercano, para avanzar cuando no hay nada que atacar.
- **Clérigo:** su objetivo es el aliado más herido.
- **Orden:** juega primero la mejor orden de todo el ejército, así que las unidades que pueden rematar actúan
  antes.
- **Prudencia:** el peso de la amenaza baja con los turnos. Sin eso, dos IA prudentes se quedaban mirándose hasta
  el turno 40; los tests lo comprueban.
- `RandomCommander` mueve y ataca al azar. Sirve de referencia.

## Demo

- **Jugar:**
  - clic en una unidad azul para ver en azul sus casillas alcanzables y enmarcados en rojo los objetivos posibles;
  - clic en una casilla para moverte;
  - clic en un objetivo lejano para que la unidad vaya sola a la mejor casilla desde la que atacarlo y actúe;
  - `W` espera y el clic derecho deshace un movimiento sin acción;
  - `Enter` termina el turno.
- **Previsión:** al pasar el ratón sobre un enemigo con una unidad seleccionada se ve el daño en los dos sentidos.
- **Amenaza (`T`):** tiñe de rojo las casillas que Red puede golpear, más oscuras cuanto más daño llega.
- **Turno de la IA:** se ve orden a orden, con números flotantes, destellos y un registro de lo que hace cada
  unidad y por qué.
- **Controles de la IA:** deslizadores de prudencia y de velocidad.
- **Piloto automático (`P`):** la IA juega también con Blue.

## Tests (`Prototypes.GridTactics.Tests`)

- El bosque cuesta 2, el agua bloquea y el alcance respeta el movimiento.
- Los enemigos bloquean; los aliados se atraviesan pero no se ocupan.
- Daño con cobertura, con magia y con el mínimo de 1.
- El contraataque solo llega si el atacante está dentro del alcance del objetivo; los arqueros no disparan pegados.
- La colina alarga el alcance del arquero.
- Actuar aplica la previsión; una eliminación no tiene contraataque y termina la partida.
- Curar no pasa de la vida máxima, y a quien está entero no se le puede curar.
- Los movimientos respetan turno, distancia y un movimiento por turno.
- Los mapas generados están conectados y las unidades empiezan en casillas libres.
- La IA remata cuando puede.
- La IA gana a la aleatoria en al menos 11 de 12 mapas, alternando lados.
- IA contra IA termina antes del límite de turnos.

## Idea tomada

El género de tácticas por turnos (lista de ideas propia).
