# 05 · Arcade submarino

Escena `DD_DeepDive` · código en `Project/Assets/05_DeepDive`.

## Idea

*Swordfish* de Lague es un arcade bajo el agua. Tomo eso: moverse bajo el agua es el reto. Todo lo demás es
mío: perlas en un fondo ondulado, medusas, una corriente y aire limitado.

## Movimiento

- **Empuje** de 14 m/s² en la dirección de las teclas.
- **Arrastre** `k·v + c·|v|·v` (k = 0,4 s⁻¹, c = 0,9 m⁻¹), con v **relativa al agua**. Con corriente, un buzo
  quieto acaba moviéndose a la velocidad del agua, no parado.
- El arrastre es rígido a alta velocidad, así que se integra de forma implícita:
  `v_rel ← (v_rel + a·dt) / (1 + (k + c|v_rel|)·dt)`. Es estable con pasos grandes y su punto fijo es justo la
  velocidad terminal.
- **Lastre** −1…1: ±3 m/s² vertical. Neutro mantiene la profundidad.
- Fuera del agua solo hay gravedad.

## Comprobado contra la teoría

| Magnitud | Fórmula | Valor |
|----------|---------|-------|
| Velocidad máxima | raíz de `T = k v + c v²` | 3,73 m/s |
| Subida con lastre | ídem con T = 3 | 1,62 m/s |
| Frenada de v₀ a v₁ | `ln((k + c v₀) / (k + c v₁)) / c` | ±2 % en el test |

## Juego

- 40 s de aire bajo el agua; en la superficie se rellena en 3 s.
- Perlas en el fondo: valen `1 + profundidad / 8`.
- Corriente hacia la derecha entre 7 y 11 m, máxima a 9 m.
- Medusas que derivan: picar cuesta un 15 % del aire, empuja y deja 1,2 s sin control.

## Bot

Elige la perla con mejor valor por distancia, pero solo si le llega el aire para ir y volver con un 40 % de
margen. Sube cuando el aire restante no cubre la subida con un 50 % de margen, y se aparta de las medusas. En 4
inmersiones de 3 minutos nunca se queda sin aire y hace unos 134 puntos de media. La más profunda llega a 25,8 m.

## Tests (`Prototypes.DeepDive.Tests`)

- Velocidad terminal con empuje máximo (±0,5 %) y comprobación de `T = k v + c v²`.
- Distancia de frenada según la ley de arrastre (±2 %).
- Lastre neutro: se para y mantiene la profundidad; lastre máximo: sube a su velocidad terminal.
- Corriente: el buzo quieto se mueve con ella; máxima en el centro de la franja, nula fuera.
- Aire: dura 40 s; fuera del agua el buzo vuela como una piedra y respira.
- Medusa: pica una vez y deja escapar.
- El bot nunca se ahoga y puntúa.

## Idea tomada

Sebastian Lague, *Swordfish* (`R41`).
