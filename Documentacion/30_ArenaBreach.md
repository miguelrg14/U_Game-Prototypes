# 30 · Arena Breach (disparos en primera persona)

Escena `AB_ArenaBreach` · código en `Project/Assets/30_ArenaBreach`, sobre la base común `_Shared/Scripts/World`.

## Idea

Un patio cerrado y seis oleadas de robots. Los robots **pelean como un grupo**: comparten el último sitio donde te vieron
(nunca más que eso), eligen dónde ponerse y salen a disparar a la vez.

## Cómo eligen el terreno (`Squad.Worth`)

Cada robot puntúa las celdas a las que puede llegar:

- que lo tapen agachado desde donde cree que estás;
- que pueda disparar poniéndose de pie o asomándose a la celda de al lado;
- la distancia que prefiere (cerca el de asalto, lejos el tirador);
- lo que cuesta llegar, la altura y no amontonarse con los demás ni atacar todos por el mismo lado.

Al que ya está más hacia tu costado le toca **rodearte**: para él puntúa más lo que queda a tu espalda. La tecla M enseña
este mapa en verde para uno de ellos.

## Salir juntos

Una cabeza cada vez es fácil de tratar, así que esperan un momento a que haya otro listo. Si recargas delante de ellos o te
queda poca vida, salen antes. Si miran donde creían que estabas y no estás, buscan por el terreno cercano que nadie ve.

## Las armas (`Battle.cs`)

| Arma | Qué tiene |
|---|---|
| Fusil | Automático. El retroceso es siempre el mismo dibujo, primero arriba y luego de lado a lado, y se puede aprender |
| Dispersión | Nueve perdigones, pierde fuerza a partir de 9 m |
| Raíl | Un disparo que atraviesa a varios robots; seis recargas por oleada |

La cabeza cuenta doble. Tus disparos son instantáneos; los de los robots vuelan y se pueden esquivar. El hueco de la mira es
el tamaño real de la dispersión.

## El patio (`Arena.cs`)

Una mitad es la otra girada, para que ningún lado sea mejor. Cada pieza se deshace si deja suelo aislado.

## Lo que se midió

Cuarenta combates por bando contra el piloto automático, con el mismo límite de tres disparando a la vez:

| | En grupo | Andando de frente |
|---|---|---|
| Tiempo a la vista | 27 % | 31 % |
| Ángulo entre dos robots, visto desde ti | 79° | 66° |
| Daño que hacen por robot | 11,1 | 12,4 |
| Combates que gana el piloto | 15 | 6 |

Es decir, pensar los tiene más cubiertos y más repartidos, pero **no los hace más peligrosos para el piloto**: que vengan
todos de golpe le hace más daño, porque apunta muy bien a lo que asoma y mal a mucho a la vez. No se ha medido con personas.

## Controles

| Tecla | Acción |
|---|---|
| Clic / Tab | Coger el ratón / soltarlo |
| WASD, Espacio, Mayús o C | Moverse, saltar, deslizarse |
| Izquierdo, R | Disparar, recargar |
| 1, 2, 3 o rueda | Cambiar de arma |
| M / P | Ver lo que piensan / piloto automático |
| Intro / N | Empezar de nuevo / otro patio |

## Pruebas

Siete: los patios son iguales por los dos lados y se recorren enteros; el retroceso se repite y se va; los disparos dan a lo
que hay delante y no tras un muro; la cabeza cuenta doble; se esconden donde no se les ve y pueden disparar desde al lado;
solo saben lo que han visto; el grupo está menos a la vista y más repartido, y ningún combate se atasca.

## Sonido compartido

El generador de sonidos de Night Shift pasó a `_Shared/Scripts/Audio/Synth.cs`; ahora lo usan los dos.
