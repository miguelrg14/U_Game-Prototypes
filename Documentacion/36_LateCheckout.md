# 36 · Late Checkout (fuga de un hotel)

Escena `LC_LateCheckout` · código en `Project/Assets/36_LateCheckout`.

## Idea

El género de escapar de un sitio con horarios y vigilancia, en un mundo propio: un hotel con un servicio excelente del que nadie se
marcha. Los demás huéspedes ya se han rendido y siguen el horario.

## Qué está mal visto (`Stay.cs`)

Que te vean no importa. Importa que te vean **donde no toca** (zonas de personal, otras habitaciones, el pasillo a deshora) o
**haciendo lo que no toca** (abrir cajones, picar la pared). La sospecha sube según lo cerca y lo centrado que estés en el cono, y
al llegar al tope te persiguen. Corren más que tú, pero pierden la pista si doblas una esquina.

Pasan lista en cada comida. Si faltas, todos ven un 35 % más lejos hasta que acabe.

Si te pillan, cada cosa vuelve a su cajón, también las piezas de lo que habías montado. Lo guardado en tu cómoda se salva.

## Las tres salidas

| Salida | Hace falta |
|---|---|
| Túnel del sótano | Cuchara o palanca (atizador + cordón) y lámpara |
| Puerta principal | Llave (jabón contra la maestra, y tenedor) y uniforme |
| Terraza | Ala: paraguas + sábana + cordón |

Los cajones cambian con la semilla, siempre de forma que las tres sean posibles.

## El personal (`Staff.cs`)

Cada empleado tiene turnos, y cada turno una ronda de paradas con su espera y hacia dónde mira. Sin nadie a quien perseguir no hay
azar: su siguiente paso solo depende del estado. Las puertas se cierran solas y tapan la vista.

## Prever (`Ghost.cs`)

1. Copia a los empleados y los hace andar 90 s por delante con **el mismo código** que el juego.
2. Apunta qué casillas se ven en cada cuarto de segundo.
3. Busca el camino más barato en espacio y tiempo. Esperar es un paso más.
4. Suma lo que costaría trabajar allí los segundos que haga falta, y lo que costaría seguir escondido **después**.

El punto 4 fue la clave. Sin él, el plan llegaba al cajón de la lavandería sin ser visto y se quedaba encerrado con la camarera
en la puerta. El coste de después se calcula hacia atrás desde el final, para todas las casillas a la vez.

| 12 estancias por salida | Lo pillan, por fuga (previendo) | Por el camino más corto |
|---|---|---|
| Túnel | 0 | 0,8 |
| Puerta | 0 | 16,2 |
| Terraza | 0 | 1,3 |

Un plan cuesta unos 40 ms.

## Dibujo

Mundo de columnas compartido: las sombras se calculan recorriendo el mapa de alturas, así que las puertas cortan la luz al abrirse
y la linterna del portero de noche es un cono real. El sol cruza el hotel con la hora.
