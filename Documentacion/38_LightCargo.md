# 38 · Light Cargo (la bodega es el inventario)

Escena `LC_LightCargo` · código en `Project/Assets/38_LightCargo`.

## Idea

Un dirigible, seis islas y seis días para pagarlo. El inventario de formas no es un menú: es la bodega, abierta y siempre a la vista.
Dónde va cada cosa decide cómo llega.

## Reglas (`Goods.cs`, `Hold.cs`)

La bodega son 8 × 4 celdas con las dos esquinas de abajo cortadas: 30 en total. Hay quince mercancías con forma, peso, valor y carácter.

| Quién | Qué le importa |
|---|---|
| Pescado | Se pasa en un día sin hielo al lado. Con un gato, antes |
| Jarrón y huevos | Se rompen en las tormentas sin lana al lado, y debajo de algo pesado |
| Heno, lana, hielo, queso | Se estropean junto a la estufa |
| Reloj | Se para si la nave se inclina o la agita una tormenta |
| Árbol | Quiere luz (fila de arriba), y con abejas al lado vale más |
| Yunque | Donde se ponga, la nave se inclina |

`Hold.Judge` recorre las celdas una vez, anota qué toca cada cosa y da lo que pierde por hora y el motivo. Esa misma función
estropea la carga en vuelo, calcula la previsión del panel y puntúa las ideas del piloto. Por eso la previsión no engaña.

El peso y la inclinación frenan. Con el doble de peso pero nivelada, la nave va más rápido que con la mitad en un extremo.

## Tormentas y rutas (`World.cs`)

Las cuatro tormentas se mueven, y su posición a cualquier hora se sabe. `Find` prueba rodeos y calcula cuánto rato pasaría cada uno
dentro de una tormenta **a la hora en que pasaría por allí**. No siempre se pueden evitar: a veces la isla de destino está debajo.

## El piloto (`Pilot.cs`)

1. Prueba rutas de hasta tres paradas y elige qué cargar para cada una.
2. Coloca por recocido simulado: mueve, gira, cambia, mete o saca una cosa y acepta a veces algo peor, cada vez menos.
3. Puntúa por lo que cobraría por hora, con lo que cada cosa perdería en el camino.

`Think` es un enumerador: en pantalla trabaja 5 ms por fotograma, así que no necesita hilos y funciona igual en web.

## Laboratorio

Los mismos cielos jugados de tres maneras (60 partidas de seis días, mediana de monedas):

| Manera | Monedas |
|---|---|
| Con cuidado | 2678 |
| Donde quepa | 2042 |
| Lo más junto posible | 1509 |

Apretar es lo peor, porque todo acaba al lado de todo. La deuda es de 2200: quien coloca sin mirar la paga más o menos la mitad de las
veces.

## Dibujo

- Los modelos se construyen por código con cajas redondeadas, bolas y perfiles torneados (`Shapes.cs`, `Models.cs`).
- El casco es una silueta por tramos, con las tablas del corte pintadas en filas.
- Un solo shader dibuja objetos, cielo y nubes. El sol da siempre desde el lado de la cámara para que la bodega no quede a oscuras, y de
  noche se enciende un farol.
- Las piezas siguen a la nave al inclinarse porque su sitio se calcula en el espacio de la nave.
