# 37 · Five Firsts (criaturas que evolucionan y se editan)

Escena `FF_FiveFirsts` · código en `Project/Assets/37_FiveFirsts`.

## Idea

El género de crear una criatura y verla evolucionar, en un mundo propio. En la isla hay cinco cosas que nadie ha hecho nunca, y cada
una pide un cuerpo distinto. El tuyo lo cambias a mano en el nido. Los salvajes cambian solos.

## Un cuerpo son catorce números (`Genes.cs`)

De ellos sale todo: alcance, velocidad, nado, vista, fuerza, vida y **coste en materia**. El mismo coste se usa de dos formas:

- Para quien edita, es un presupuesto: 4 al empezar, hasta 3 más por comer y 1 por cada hazaña.
- Para un salvaje, es hambre.

## La isla (`Island.cs`)

Cada uno come lo que alcanza, huye de quien podría comérselo y, si le sobra energía, deja un hijo casi igual. Nadie elige quién
va bien. Una especie no pasa de 22 individuos, y el hueco que deja una extinguida lo ocupan hijos cambiados de otra.

El laboratorio del panel vive el mismo principio en tres islas:

| Isla | Qué pasa |
|---|---|
| Comida baja | Se quedan pequeños: alcance de 0,8 a 1,2 m |
| Comida alta | Crecen patas y cuello: de 2,3 a 3,5 m |
| Con cazadores | Ven más lejos que sin ellos |

## Soñar cuerpos (`Dreamer.cs`)

`Ready(cuerpo, hazaña)` da 1 o más si debería poder. La búsqueda parte del cuerpo inicial, prueba 3000 cambios pequeños sin pasarse
de materia y se queda con los que mejoran. El editor la ofrece como botón, y el piloto la usa para las cinco: tarda entre 2 y 5
minutos de juego.

## Dibujar cualquier cuerpo (`Creature.cs`)

1. **Piel**: tronco, cuello, cabeza y cola son formas que se funden en un campo de distancias, convertido en malla cerrada. El color
   y la oclusión se calculan en cada vértice con el mismo campo.
2. **Doblarse**: el vertex shader mueve la cola y gira el cuello. La misma función está en C# para que ojos, colmillos y cuernos vayan
   donde va la piel.
3. **Patas**: cada pie se queda en el suelo hasta que su cadera se aleja demasiado, y entonces da un paso hacia donde va a hacer falta.
   La rodilla sale de dos huesos.
4. **Extremidades en lote**: cada una son dos extremos y dos radios en una lista de 48. Cuernos y espinas también van así, porque son
   más finos que las celdas de la piel y en la malla se rompían.
5. **Sombras**: el suelo es plano, así que la sombra es el propio objeto tumbado a lo largo de la luz, con stencil para que cada píxel se
   oscurezca una sola vez.

Un recién nacido se ve como un huevo hasta que hay tiempo de calcular su malla.
