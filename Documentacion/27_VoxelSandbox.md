# 27 · Voxel Sandbox (cubos)

Escena `VX_VoxelSandbox` · código en `Project/Assets/27_VoxelSandbox`.

## Idea

Una isla de 96 × 48 × 96 bloques (442.368) en mitad del mar, para cavar, construir e iluminar. El mundo es finito y cabe
en una sola tabla, así que no hay que cargar trozos sobre la marcha: el interés está en la malla y en la luz.

## La isla (`World.cs`)

- La altura suma cuatro octavas de ruido, y se hunde bajo el mar antes de llegar al borde.
- Hay túneles donde dos ruidos 3D pasan a la vez por su valor medio. No se abren cerca del agua, que quedaría colgando.
- Los árboles guardan cuatro bloques de distancia entre sí.

## La malla (`Mesher.cs`)

El mundo se dibuja en secciones de 16³. Solo salen las caras que se ven, y las vecinas iguales se unen en un rectángulo.
"Igual" incluye la sombra y la luz de las esquinas: una cara solo se estira por el eje en el que su luz no cambia.
En la isla 1, 44.835 caras quedan en 26.262 rectángulos. Un suelo liso de 256 caras queda en uno.

Cada esquina se oscurece según los tres bloques que la rodean, y el rectángulo se corta por la diagonal que deja la sombra
pareja. El dibujo de los bloques sale de la posición en el mundo, dentro del shader, y no necesita texturas.

## La luz

Cada celda guarda dos luces de 0 a 15, la del cielo y la de las lámparas, por separado. Así la noche solo cambia un número
del shader y no toca la malla.

- La luz avanza de celda en celda y pierde uno por paso. La del cielo baja recta sin perder nada.
- Al cambiar un bloque, primero se apaga lo que dependía de él. Las celdas más brillantes que aparecen por el camino
  no dependían de él, y desde ellas vuelve a entrar la luz.

En la prueba, mil cambios seguidos en un hueco pequeño visitan de media 70 celdas cada uno, y al final la luz es idéntica
a la calculada desde cero.

## Andar y apuntar

- `Walker.cs`: una caja que se mueve eje por eje, con lo que resbala por las paredes. Nunca avanza más de 0,4 bloques de
  una vez, y así ninguna caída atraviesa el suelo.
- `Raycast` recorre las celdas que toca la línea de visión, sin saltarse ninguna, y devuelve también por qué cara entra:
  ahí se coloca el bloque nuevo.

## Guardar

Se escriben la semilla y los bloques que cambiaron. El resto de la isla vuelve a salir de la semilla.

## Controles

| Tecla | Acción |
|---|---|
| Clic / Tab | Coger el ratón / soltarlo |
| WASD, Mayús, Espacio | Andar, correr, saltar o nadar |
| F | Volar (Espacio sube, C baja) |
| Izquierdo / derecho | Quitar / poner un bloque |
| 1–9 o rueda | Elegir bloque |
| K / L | Guardar / cargar |
| P | Piloto automático: construye una cabaña bloque a bloque |
| R | Otra isla |

## Pruebas

Diez: la luz se apaga por pasos y no atraviesa muros; mil cambios dan la misma luz que empezar de cero; la malla unida
cubre la misma superficie con menos rectángulos; los triángulos miran hacia fuera; el rayo acierta bloque y cara; el
jugador aterriza, choca y sube un escalón; solo se guarda lo cambiado; todas las islas tienen costa, árboles y sitio para
la cabaña.
