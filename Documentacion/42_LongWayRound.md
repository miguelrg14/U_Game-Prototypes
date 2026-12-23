# 42 · Long Way Round

Escena `LW_LongWayRound` · código en `Project/Assets/42_LongWayRound`. La idea del género viene de un juego de Sebastian Lague; el mundo, las reglas y el código son propios.

## Idea

Eres quien cose un planeta de retales, tan pequeño que una aguja bien lanzada le da la vuelta y regresa a tu mano. Por los rotos de la tela salen polillas y otros bichos a robar los seis botones que lo mantienen unido.

La órbita cuenta en cuatro reglas:

- Un roto se cierra con tres puntadas desde lados distintos. Desde un mismo sitio, el camino corto y el largo ya dan dos lados opuestos.
- Una aguja que pasa de media vuelta se vuelve dorada: hace el doble de daño y atraviesa caparazones.
- Tu propia aguja vuelve: si no la coges, te pincha.
- El gorgojo apunta con el mismo resolutor que tú, desde detrás del horizonte.

## El planeta (`Planet.cs`)

El relieve se describe con suma de bultos, y la gravedad tiene en cuenta esos bultos: va de 7,46 a 9,14 m/s². En un planeta suave, el suelo queda a nivel en su propia gravedad con un error de 0,04°. El radio va de 10,4 a 13,2 m.

## Las órbitas (`Orbit.cs`)

La aguja se integra a paso fijo. En 100 lanzamientos de 20 segundos la energía cambia como mucho 8 partes en 100.000. La predicción que se dibuja usa el mismo código que el vuelo, así que coinciden.

## Apuntar (`Aimer.cs`)

En una esfera perfecta hay una fórmula exacta para llegar de un punto a otro. Aquí hay bultos:

| | Error |
|---|---|
| Fórmula exacta, planeta redondo | 0,008 m en el peor de 542 casos |
| Fórmula exacta, planeta con bultos | 3,0 m de media |
| Resolutor, planeta con bultos | 0,011 m en los tiros aceptados |

El resolutor parte de la fórmula, vuela la aguja «en su cabeza» y corrige. De 100 parejas de puntos al azar encuentra camino corto en todas y largo en el 95 %. Se reparte entre fotogramas para no dar tirones.

Desde el 99 % de los sitios existe una vuelta completa, y desde el 61 % la aguja regresa a la mano.

## El piloto automático (`Tailor.cs`)

| 32 partidas por nivel | Gana | Duración media |
|---|---|---|
| Calma | 30 | 374 s |
| Viento | 28 | 500 s |
| Tormenta | 23 | 592 s |

Da unas 34 puntadas por partida, 12 de ellas por el camino largo. Quien no lanza nunca pierde en la primera oleada.

## Aspecto

La tela se dibuja en el shader: trama, estampados y pespuntes en las costuras. El sol sigue a la cámara, así que no hay cara nocturna.

## Para hacer imágenes

`-lwBot -lwLevel -lwSeed -lwWave -lwTime -lwAim -lwMap 0 -lwStill -lwShow tailor|grub|weevil|beetle|tear|long -lwFps`
