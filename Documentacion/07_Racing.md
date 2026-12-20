# 07 · Carreras

Escena `RC_Racing` · código en `Project/Assets/07_Racing`.

## Idea

Parto de mi prototipo de carreras de *Unity-Lab*. Allí los coches usan WheelCollider y la IA sigue waypoints
con bigotes de raycast. Aquí lo reescribo desde cero en 2D cenital, con un modelo propio que se puede medir.

## Circuito

- Curva Catmull-Rom cerrada por 14 puntos de control, muestreada en 336 puntos con su distancia acumulada.
- `Project(p)` devuelve la distancia a lo largo de la vuelta y el desplazamiento lateral con signo (izquierda
  positiva).
- La curvatura sale del giro de la tangente en ±3 m.

## Coche

- **Modelo de bicicleta:** velocidad de giro `v · tan δ / batalla`.
- **Motor:** 9 m/s². **Frenos:** 16 m/s², que nunca dan marcha atrás.
- **Arrastre:** `0,15 v + 0,0045 v²`, así que la punta es 31,1 m/s (112 km/h).
- **Agarre lateral:** 13 m/s² (1,33 g). Si `v · ω` pide más, el giro se recorta y el coche abre la trazada
  (subviraje).
- **Hierba:** 6 m/s² de agarre y más arrastre.
- **Choques:** los coches son discos. Al solaparse se separan, y el que empuja pierde un 3 % de velocidad.

## Progreso

- La distancia de vuelta se desenvuelve siguiendo sus cambios pequeños, así que es un número continuo.
- Solo cuenta lo más lejos que se ha llegado, así que ir marcha atrás o cruzar la meta adelante y atrás no
  suma vueltas.
- Doce puntos de control: rebanadas iguales de esa distancia.
- La clasificación ordena por tiempo de llegada y, si no, por distancia.

## IA

- **Persecución pura:** apunta a un punto `6 + 0,45 v` metros por delante, sobre su carril.
- **Velocidad objetivo:** la más baja de las próximas curvas en 120 m, contando con poder frenar hasta ellas:
  `v ≤ √(v_curva² + 2 · a · d)`, con `v_curva = √(agarre · habilidad / κ)`.
- **Cinco bigotes** de 14 m detectan hierba y coches, y empujan el volante hacia el lado libre.
- La habilidad (la parte del agarre que se atreve a usar) separa a los pilotos.

## Tests (`Prototypes.Racing.Tests`)

- El circuito es cerrado y la proyección recupera la distancia (0,3 m) y el desplazamiento.
- Con el acelerador a fondo el coche llega a la velocidad punta calculada.
- El giro nunca pide más agarre que el disponible, y a más velocidad el radio es mayor.
- Los frenos paran el coche en v/a segundos sin dar marcha atrás.
- Solo avanzar cuenta: una vuelta hacia atrás o ir y venir sobre la meta no suman.
- La clasificación pone primero al que va más lejos.
- Nada se mueve durante la cuenta atrás.
- Los cuatro pilotos de IA acaban las vueltas sin salirse de verdad, a más del 45 % de la velocidad punta de
  media.
- El piloto más hábil gana.

## Idea tomada

Mi prototipo de carreras de [Unity-Lab](https://github.com/miguelrg14/Unity-Lab).
