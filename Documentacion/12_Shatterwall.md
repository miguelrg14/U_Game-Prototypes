# 12 · Muro de cristal (pala y bola)

Escena `SW_Shatterwall` · código en `Project/Assets/12_Shatterwall`.

## Idea

El género de pala y bola contra un muro de ladrillos, con tres muros propios.

## Física

- **Pala:** el punto de contacto fija el ángulo de salida, de 0° en el centro a 60° en los extremos. Así se apunta.
- **Bola:** su velocidad es siempre exacta. Los rebotes solo la giran, y cada ladrillo roto la sube 0,08 m/s, de 9
  a 15.
- **Colisión:** subpasos de medio radio, círculo contra rectángulo y rebote por el lado de menor solape. Nunca
  atraviesa un ladrillo, ni a velocidad máxima.
- **Ladrillos:** de 1 a 3 golpes según la fila. Los de acero no se rompen.
- **Potenciadores** (14 % por ladrillo):
  - pala ancha;
  - bola lenta (×0,65);
  - multibola: cada bola se parte en tres, a 20°.

## Bot

- Predice dónde cruzará la bola la altura de la pala, plegando el camino en las paredes como un rayo entre dos
  espejos.
- Se coloca para que la bola salga hacia una columna con ladrillos.
- La columna cambia con cada devolución. Con una fija entraba en bucles contra el acero y no acababa el muro 2.

## Tests (`Prototypes.Shatterwall.Tests`)

- El punto de contacto da el ángulo: a un cuarto del extremo, 30°.
- Los rebotes conservan la velocidad.
- La predicción pliega bien en las paredes.
- Los ladrillos duros aguantan sus golpes y el acero no se rompe.
- A velocidad máxima la bola no atraviesa ladrillos.
- Fallar quita una vida y vuelve a sacar.
- Los tres potenciadores funcionan.
- El bot acaba los dos primeros muros con dos semillas.

## Idea tomada

El género de pala y bola (lista de ideas propia).
