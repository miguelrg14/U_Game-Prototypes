# 08 · Escaramuza (estrategia en tiempo real)

Escena `SK_Skirmish` · código en `Project/Assets/08_Skirmish`.

## Idea

Parto de mi RTS de *Unity-Lab*: selección por caja, máquinas de estados, una matriz de visión y un comandante
de IA. Aquí lo reescribo desde cero en un mapa 2D de 80 × 50 m, con dos bases y recursos.

## Unidades

| Unidad | Coste | Vida | Alcance | Notas |
|--------|-------|------|---------|-------|
| Base | — | 800 | — | Entrena de una cola pagada (máximo 5) |
| Trabajador | 50 | 40 | — | Lleva 10 cristales por viaje |
| Soldado | 70 | 90 | cuerpo a cuerpo | 9 de daño cada 0,8 s |
| Artillería | 110 | 55 | 3,5–10 m | Proyectil de 0,9 s con 1,6 m de salpicadura; se aleja si está cerca |

## Sistemas

- **Matriz de visión:**
  - Filas para las unidades del equipo A, columnas para las del B.
  - Cada par se mide una vez por paso y sirve a los dos lados.
  - Un test barato por eje salta los pares lejanos.
  - Avisa cuando un enemigo entra o sale de la vista.
  - Al quitar una unidad, sus enemigos reciben el aviso de salida.
- **Puestos de cosecha:**
  - Dos huecos por cristal.
  - Quien los encuentra ocupados espera en una cola FIFO.
  - Al soltar un hueco, lo coge el primero de la cola.
- **Máquina de estados por orden:** reposo, mover, atacar moviéndose, atacar y cosechar.
  - Cosechar tiene sus fases: ir, esperar, minar y volver.
  - En reposo o atacando moviéndose, la unidad lucha con lo que ve.
- **Separación:** las unidades que se solapan se empujan; las bases no se mueven.
- **Selección:** caja en cualquier dirección o clic. Clic derecho:
  - sobre un enemigo, atacar;
  - sobre un cristal, cosechar (trabajadores);
  - sobre el suelo, atacar moviéndose, en espiral alrededor del punto.

## Comandante de IA

- Mantiene ocupados a los trabajadores y entrena hasta seis.
- Después entrena dos soldados por cada pieza de artillería.
- Ataca la base enemiga cuando el ejército llega al umbral, y sube el umbral dos unidades cada vez.
- Si un enemigo se acerca a menos de 18 m de su base, el ejército vuelve a defenderla.

## Tests (`Prototypes.Skirmish.Tests`)

- La caja selecciona solo unidades propias dentro, en cualquier dirección, nunca la base.
- La matriz avisa de entradas y salidas según el radio de cada observador, y no mide pares lejanos.
- Los puestos de cosecha respetan el orden de llegada.
- Tres trabajadores llevan cristales a casa sin perder ni inventar ninguno, y uno espera turno.
- Entrenar cuesta y tarda lo que debe.
- Un soldado en reposo lucha contra lo que entra en su vista, y no ve lo que queda fuera.
- La artillería se aleja si está demasiado cerca y dispara desde lejos.
- El comandante gana a un rival que no hace nada.
- Dos comandantes acaban la partida.

## Idea tomada

Mi RTS de [Unity-Lab](https://github.com/miguelrg14/Unity-Lab).
