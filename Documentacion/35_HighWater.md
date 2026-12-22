# 35 · High Water (un minuto y muchos días)

Escena `HW_HighWater` · código en `Project/Assets/35_HighWater`.

## Idea

El género de coger lo que se pueda en un minuto y vivir de ello. Aquí es una riada: se sube al ático lo que da tiempo, la casa
se suelta y flota. Mundo, familia y sucesos son propios.

## La casa (`House.cs`)

Nueve habitaciones en casillas de medio metro. Los tabiques se mueven con la semilla. Las puertas salen de unir las habitaciones en
orden al azar hasta que están todas conectadas, y tres más para que haya otro camino. Los muebles nunca tapan una puerta.

## El minuto (`Dash.cs`)

Cuatro huecos en los brazos; las cosas ocupan uno o dos. La velocidad baja un 9,5 % por hueco y con la profundidad. El agua entra
por el lado del río y sube más deprisa al final. Paso fijo de 1/60 s: el minuto es el mismo en un ordenador lento.

## El plan (`Runner.cs`)

Qué coger, en qué orden y cuándo volver a la escalera. Son demasiados órdenes para probarlos todos, así que se quedan los 120
mejores en cada paso (búsqueda en haz), por valor entre segundos. Las distancias rodean paredes y muebles (Dijkstra). Con haz de
uno es ir a por lo mejor de cada momento; sin haz, a por lo más cercano.

| Cómo corre | Huecos salvados, de 38 | Personas rescatadas, de 4 | Acaba mal |
|---|---|---|---|
| Lo más cercano | 24,7 | 1,76 | 31 % |
| Lo mejor cada vez | 24,5 | 2,73 | 13 % |
| Plan (30) | 25,8 | 2,93 | 12 % |
| Todo, sin reloj | 38 | 3,74 | — |

Importa mucho más **qué** se coge que cuánto: el más torpe sube los mismos huecos.

## Cuánto vale cada cosa (`Lab`)

El plan necesita un valor por cosa, y a ojo salía mal. El laboratorio llena áticos al azar y vive cada uno dos veces, con la cosa y
sin ella, con la misma suerte. La diferencia en personas rescatadas es el valor. La lona, 0,74: la lluvia es la única agua que no
se acaba. El libro, 0,50, por el ánimo. Una lata, casi nada, porque se puede salir a por más.

## El ático (`Attic.cs`, `Happenings.cs`)

- Cada persona tiene sed, hambre y ánimo. Sin beber, cuatro días.
- Quien sale en la puerta tarda de uno a tres días. La cuerda baja el riesgo; el hacha y Otto traen más.
- Tres salidas: las colinas (corriente, mapa y remos), el barco (cinco trozos de mensaje por radio) y el motor en el cielo (bengalas).
- Los sucesos son datos con un lenguaje mínimo (`food+4 hurt lose Axe`), y un test prueba todas las respuestas.
