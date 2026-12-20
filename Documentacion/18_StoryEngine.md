# 18 · Motor de historias (base de novela visual)

Escena `SE_StoryEngine` · código en `Project/Assets/18_StoryEngine`.

## Idea

La base de una novela visual: un lenguaje de guion propio, un escenario con personajes cuyos gestos cambian según
el ánimo, una caja de texto que escribe letra a letra, decisiones, historial, modos automático y saltar, guardar y
cargar. Incluye un comprobador que recorre todos los caminos de la historia. La historia de ejemplo, «The Last
Ferry», está escrita para la demo.

## El lenguaje (`Story.cs`)

Una orden por línea:

| Línea | Significado |
|---|---|
| `ines: texto` | Habla un personaje (una sola palabra antes de los dos puntos) |
| `texto` | Narración. Si hay un espacio antes de los dos puntos, también es narración |
| `? texto -> etiqueta` | Opción. Las opciones seguidas forman un grupo |
| `? texto [if trust >= 2] -> etiqueta` | Opción que solo aparece si se cumple la condición |
| `: etiqueta` | Marca un sitio |
| `=> etiqueta` | Salta |
| `@if lamp >= 1 -> etiqueta` | Salta si se cumple |
| `~ trust += 1` (`-=`, `=`) | Cambia un número |
| `@scene`, `@show nombre lugar ánimo`, `@hide nombre` | Monta el escenario |
| `@end` | Termina |

- `{variable}` dentro del texto se sustituye por su valor.
- **El analizador no se para en el primer error:** los apunta todos con su línea. Detecta etiquetas que no existen
  o están repetidas, opciones sin flecha, condiciones ilegibles y órdenes desconocidas.

## Ejecución

- `StoryRunner.Next()` ejecuta órdenes hasta la siguiente línea que leer o grupo de opciones que elegir.
  `Choose(i)` sigue por la opción elegida.
- Guarda las variables, el escenario (quién está, dónde y con qué ánimo), el historial y las líneas leídas.
- **Guardar** produce una sola línea de texto: posición, escena, actores y variables. Cargar la reconstruye y
  vuelve a mostrar la misma línea.

## Comprobador (`StoryCheck`)

- Desde cada punto de decisión prueba todas las opciones sobre copias de la historia. No repite posiciones ya
  exploradas con los mismos números.
- Informa de:
  - los finales alcanzados (la variable `ending`);
  - las etiquetas a las que ningún camino llega;
  - los caminos que se salen del guion sin `@end`;
  - los grupos de opciones donde ninguna es posible.
- Con la historia de ejemplo encuentra 11 caminos y los 3 finales, sin etiquetas huérfanas. Ser sincero al
  principio cambia qué opciones aparecen después.

## Demo

- **Escenarios:** tres, dibujados con formas: muelle al atardecer, interior del faro y mar con niebla. El faro se
  enciende cuando la historia pone `lamp = 1`.
- **Personajes:** cuerpo, cabeza y pelo. Ojos, cejas y boca cambian con el ánimo (`calm`, `happy`, `worried`,
  `cold`, `soft`). Quien no habla se oscurece, y los personajes aparecen y desaparecen con fundido y se deslizan a
  su sitio.
- **Texto:** letra a letra con velocidad ajustable. Clic o espacio completa la línea y luego avanza.
- **Modos:** automático (pausa según la longitud), Ctrl salta lo ya leído, L muestra el historial, F5 / F9 guardan
  y cargan.

## Tests (`Prototypes.StoryEngine.Tests`)

- Personaje o narración, incluso con dos puntos dentro de la narración.
- Las opciones saltan a su etiqueta.
- Las condiciones ocultan opciones y deciden saltos, y la interpolación funciona.
- El escenario sigue `@show`, `@hide` y `@scene`, con su ánimo por defecto.
- Los errores se informan con su línea.
- Guardar y cargar vuelve a la misma línea con las mismas variables y ánimos.
- La historia de ejemplo tiene tres finales y ningún callejón sin salida.
- El comprobador encuentra etiquetas inalcanzables y caminos sin final.

## Idea tomada

El género de novela visual (lista de ideas propia).
