# 33 · Borrowed Time (mazo que crece)

Escena `BT_BorrowedTime` · código en `Project/Assets/33_BorrowedTime`.

## Idea

El género de subir con un mazo que se va haciendo. La vuelta de tuerca: **no hay turnos ni energía**. Cada carta cuesta marcas de
reloj, y a quien le toque actuar en ese rato, actúa. Se ve en el reloj de arriba antes de jugar la carta. Retrasar un golpe dos
marcas puede valer más que cubrirse.

## Las reglas (`Fight.cs`)

- **Jugar** una carta hace su efecto en el momento y luego corre el reloj lo que cuesta. Quien muere antes no llega a actuar.
- **Dar cuerda** suelta la mano y coge otra. También tarda, y al acabar se va la guardia.
- **Rust**: los próximos golpes hacen la mitad más. **Burn**: muerde cada cuatro marcas y baja uno. **Might**: suma a cada golpe.

## Cartas como datos (`Cards.cs`)

Una carta son números. El texto se escribe a partir de ellos, y también el dibujo, las reglas y lo que piensa la máquina, así que
el texto no puede decir otra cosa que la que pasa. Hay 21 cartas que ganar, cada una con su mejora.

## La máquina que juega (`Player.cs`)

Prueba en copias todos los órdenes de la mano, hasta un límite, y se queda con el primer paso del mejor. Las copias tienen el
mazo **boca abajo**: saben cuántas cartas robarían, no cuáles.

Subidas ganadas, de 300 a 400 por casilla:

| Quién juega | Fácil | Normal | Difícil |
|---|---|---|---|
| Al azar | 10 % | 3 % | 0,3 % |
| Solo mira la carta siguiente | 22 % | 8 % | 4 % |
| Busca en toda la mano | 96 % | 73 % | 29 % |

## El laboratorio (`Lab.cs`)

El botón *Measure* juega 300 subidas cogiendo cualquier carta que salga y dice cuántos mazos con cada una llegaron arriba. Con
eso se ajustó el juego, midiendo con 4.000 subidas:

| Carta | Antes | Cambio | Después |
|---|---|---|---|
| Furnace | 70 % | Burn 5 a 4 | 56 % |
| Sweep | 44 % | Golpe 6 a 8 | 55 % |
| Blueprint | 47 % | Roba 2 a 3 | 54 % |
| Shield Bash | 48 % | Suma guardia 4 | 56 % |
| Todas | 44 a 70 % | | 52 a 65 % |

## Lo que salió al ajustarlo

- **Horizonte**: la máquina casi no jugaba cartas. Cobraba el golpe enemigo solo al caer, así que dejar pasar tiempo parecía
  gratis hasta la última marca y terrible después. Ahora se paga poco a poco según se acerca.
- La cifra de los objetos engaña: solo los dejan los enemigos duros, y quien los tiene ya venía fuerte.

## Controles

| Acción | Tecla |
|---|---|
| Jugar una carta y elegir a quién | Clic, o 1 a 9 |
| Dejarla en la mano · dar cuerda | Clic derecho · Espacio |
| Piloto · misma torre · otra | P · Intro · N |
