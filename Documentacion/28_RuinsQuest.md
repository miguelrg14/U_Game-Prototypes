# 28 · Ruins Quest (aventura en tercera persona)

Escena `RQ_RuinsQuest` · código en `Project/Assets/28_RuinsQuest`, sobre la base común `_Shared/Scripts/World`.

## Idea

Una ruina de dieciséis salas, distinta en cada partida. Tres llaves abren tres verjas, y tras la última espera un guardián
con la reliquia. Cada llave pide algo diferente: trepar, resolver una caja o vencer a los guardias.

## Cerraduras y llaves (`Ruins.cs`)

1. Un árbol aleatorio une las salas. La reliquia va en la sala más lejana.
2. Tres verjas se reparten por el camino que lleva a ella y parten la ruina en cuatro zonas.
3. Cada llave se esconde en la zona anterior a su verja, así que la ruina siempre se puede terminar.
4. Se añaden atajos, pero solo dentro de una misma zona: ninguno se salta una verja.

La prueba recorre 300 ruinas. En todas se llega a todo, y sin cualquiera de las llaves no se alcanza la reliquia.

## La caja

El programa tira bloques, caja y placa al azar hasta que la solución más corta pide al menos cinco empujones y varios
giros. La búsqueda recorre a la vez la caja y a quien empuja. Si sales de la sala sin resolverla, la caja vuelve a su sitio.

## La cámara (`ChaseCamera.cs`)

Cuelga de un brazo detrás de la cabeza. Cinco rayos miden cuánto sitio hay: si la piedra estorba, el brazo se acorta al
momento, y luego crece despacio. Al fijar a un enemigo se pone un poco de lado para que el héroe no lo tape.

## El combate (`Quest.cs`)

- Tres golpes seguidos; el tercero hace el doble de daño.
- La voltereta es invulnerable durante sus primeros 0,36 s.
- Los guardias avisan antes de golpear y **se turnan**: mientras uno ataca, los demás dan vueltas alrededor. El panel deja
  subir cuántos atacan a la vez.
- El guardián tiene un segundo golpe, lento y en círculo. Solo se inmuta con el tercer golpe de la serie.

## El mundo de columnas (`_Shared`)

- `Columns`: una cuadrícula en la que cada celda tiene su altura. Da colisión, rayos exactos celda a celda y rutas A*.
- `ColumnsView` y su shader: las alturas se mandan a la tarjeta como textura, y cada píxel camina por ellas hacia el sol y
  hacia cada lámpara. Las sombras salen exactas, siguen a las verjas y a la caja, y no necesitan mapas de sombras.

## Controles

| Tecla | Acción |
|---|---|
| Clic / Tab | Coger el ratón / soltarlo |
| WASD, Mayús | Andar, correr |
| Espacio | Saltar, o trepar si hay un borde delante |
| Izquierdo o J | Golpear |
| Derecho o C | Voltereta |
| F | Fijar al enemigo más cercano |
| P / N / R | Piloto automático / otra ruina / empezar de nuevo |

## El piloto automático (`Explorer.cs`)

Juega con las mismas órdenes que una persona: busca la ruta (trepando si hace falta), resuelve la caja y pelea esquivando.
Termina las doce ruinas de la prueba, en 71 s de media y sin caer.

## Pruebas

Ocho aquí y cuatro de la base común: ruinas siempre terminables, solución de la caja, el piloto acaba todas, bordes que se
trepan y muros que no, voltereta que atraviesa un golpe, un solo atacante a la vez, cámara nunca dentro de la piedra y caja
que vuelve a su sitio.
