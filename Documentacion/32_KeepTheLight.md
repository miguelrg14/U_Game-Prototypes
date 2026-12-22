# 32 · Keep the Light (defensa con torres)

Escena `KL_KeepTheLight` · código en `Project/Assets/32_KeepTheLight`, dibujado con la base común `ColumnsView`.

## Idea

El género de las torres, con dos decisiones propias: **las torres estorban**, así que el camino lo dibuja quien juega, y **la
lámpara del faro se apunta con el ratón**: lo que ilumina recibe 1,5 veces el daño. Así hay algo que hacer mientras avanza la oleada.

## El camino (`Coast.cs`)

Un campo de distancias calculado con Dijkstra desde el faro. Cada celda sabe cuánto le queda y cuál es la siguiente, así que mil
criaturas cuestan lo mismo que una. Al poner una torre se recalcula una vez. Antes de aceptarla se prueba como si ya estuviera: si
la salida, o la celda de alguien que ya está andando, se queda sin camino, no se deja construir. No se cruza en diagonal entre
dos esquinas cerradas.

## Torres y criaturas (`Siege.cs`)

| Torre | Precio | Qué tiene de particular |
|---|---|---|
| Harpoon | 30 | Rápida y barata; la armadura le quita casi todo |
| Mortar | 75 | Daña una zona; apunta adonde estará el blanco al caer |
| Coil | 85 | Salta entre tres; el doble si están mojados |
| Spray | 50 | Frena y moja |
| Lens | 110 | Quema más cuanto más tiempo sigue al mismo; atraviesa la armadura |

La armadura resta una cantidad fija a cada golpe, así que muchos golpes pequeños no sirven contra las conchas. Las crías salen de
las madres al morir. Llamar a la oleada antes de tiempo paga un oro por segundo ahorrado.

## El piloto (`Warden.cs`)

Para cada celda libre pregunta cuánto camino alcanzaría una torre ahí y cuánto se alargaría el camino. Solo una torre sobre el
camino, o pegada a él, puede cambiarlo; para las demás vale el que ya hay, y el cálculo baja a menos de la mitad.

Noches salvadas de 24, en cada mar:

| Piloto | Calma | Marejada | Tormenta |
|---|---|---|---|
| Completo | 23 | 21 | 4 |
| Sin mover la lámpara | 21 | 17 | 3 |
| Sin alargar el camino | 19 | 16 | 1 |

Con un solo tipo de torre, en marejada: arpones 2 de 12, morteros 0 de 12.

## Lo que salió al ajustarlo

- Al principio el piloto ganaba siempre y no se distinguía una estrategia de otra. La vida de las criaturas crece ahora con el
  cuadrado de la oleada.
- El cono de luz con sombras solo ilumina un trozo del suelo, pero la regla cuenta todo el sector. Se dibuja además el sector
  completo, para que se vea con exactitud quién está dentro.

## Controles

| Acción | Tecla |
|---|---|
| Apuntar la lámpara | Ratón |
| Construir, o elegir una torre | Clic izquierdo |
| Tipo de torre · mejorarla · quitarla | 1 a 5 · U · X |
| Llamar a la oleada · velocidad · ver el camino | Espacio · F · G |
| Piloto · otra vez · otra costa | P · Intro · N |
