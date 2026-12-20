# 11 · Bloques que caen

Escena `BF_Blockfall` · código en `Project/Assets/11_Blockfall`.

## Idea

El género de puzle de bloques que caen: piezas de cuatro celdas, filas completas que desaparecen. Aspecto y nombre
propios.

## Reglas

- Pozo de 10 × 22 (20 visibles).
- **Las siete formas:** solo se define su primer giro; los otros tres salen de rotar dentro de su caja:
  `(x, y) → (y, n − 1 − x)`.
- **Bolsa:** las formas salen en tandas barajadas de siete. Ninguna espera más de doce turnos.
- **Giro bloqueado:** se prueban desplazamientos pequeños, en orden: en su sitio, uno a cada lado, uno arriba, en
  diagonal y dos a cada lado. Es una tabla mía, más sencilla que las de los juegos comerciales.
- **Bloqueo:** una pieza apoyada espera 0,5 s antes de fijarse. Moverla o girarla reinicia la espera, hasta 15
  veces.
- **Guardar:** una vez por pieza.
- **Puntos:** 100, 300, 500 y 800 por 1, 2, 3 y 4 filas, por el nivel. Caída suave 1 punto por fila; caída dura,
  2. El nivel sube cada 10 filas.
- **Velocidad de caída:** de 1 s por fila a un mínimo de 0,05 s.

## Bot

- Para cada giro y columna, deja caer la pieza en una copia del tablero.
- Puntúa con cuatro rasgos:
  - filas hechas (+0,75);
  - altura total (−0,5);
  - huecos tapados (−0,4);
  - escalones entre columnas (−0,2).
- Luego gira, desliza y deja caer.
- Los pesos son deslizadores en el panel: con los huecos a cero se entierra solo.

## Tests (`Prototypes.Blockfall.Tests`)

- Cada tanda de siete trae las siete formas.
- Cuatro giros vuelven al inicio, y cada giro son cuatro celdas dentro de su caja.
- Un giro contra la pared se desplaza.
- La fila completa desaparece y lo de arriba baja.
- Más filas a la vez puntúan más, por el nivel.
- La espera de bloqueo y sus reinicios funcionan, y se agotan.
- Guardar funciona una vez por pieza.
- La caída se acelera con el nivel.
- Apilar hasta arriba acaba la partida.
- Los rasgos se cuentan bien.
- El bot hace 100 filas con dos semillas.

## Idea tomada

El género de bloques que caen (lista de ideas propia).
