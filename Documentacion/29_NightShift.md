# 29 · Night Shift (terror en primera persona)

Escena `NS_NightShift` · código en `Project/Assets/29_NightShift`, sobre la base común `_Shared/Scripts/World`.

## Idea

El sótano de un archivo, sin luz. Hay que encontrar cuatro fusibles, ponerlos en el cuadro y volver al ascensor. Allí abajo
hay algo que escucha, y **nunca se le dice dónde estás**: solo sabe lo que ve y lo que oye.

## Lo que cree la criatura (`Belief.cs`)

Guarda, para cada celda, la probabilidad de que estés en ella.

- **El tiempo** la extiende por donde habrías podido andar.
- **Mirar** vacía las celdas que ve.
- **Un ruido** la junta alrededor de donde parecía venir. Cuanto más lejos lo oye, peor lo sitúa.

La criatura va a donde hay más probabilidad cerca. Como no ve dentro de las taquillas, la duda se acumula en ellas, y al
final va a abrirlas: nadie programó que registrara taquillas, sale de la cuenta. La tecla M enseña este mapa.

## Oír y ver (`Night.cs`)

- El sonido viaja por el camino andando, así que dobla esquinas y no atraviesa muros. Correr se oye a 14 m, andar a 7 y
  agacharse a 1,5.
- Ver lleva un momento, que depende de la distancia. A oscuras te distingue a 7,5 m, agachado a 4,5 y con la linterna
  encendida a 16.
- Al perderte de vista aún sabe por dónde giraste durante medio segundo. Después vuelve a adivinar.

## Defenderse

- **Lata**: hace ruido donde cae y la atrae allí.
- **Destello**: la ciega 3 segundos si está cerca y mirando hacia ti. Gasta un tercio de la batería.
- **Taquilla**: esconde, pero no para siempre.

## El director

Tras un rato largo cerca de ti, algo se la lleva a otra parte. Si pasa mucho tiempo lejos, tiene una corazonada: una zona
amplia, nunca el sitio exacto. Se puede quitar en el panel.

## Sonido (`Sounds.cs`)

Todo se genera al arrancar con ruido y ondas: pasos, latidos, latas, puertas y el zumbido de fondo. Los pasos de la
criatura suenan según lo largo que sea el camino hasta ella.

## Controles

| Tecla | Acción |
|---|---|
| Clic / Tab | Coger el ratón / soltarlo |
| WASD, Mayús, C | Andar, correr, agacharse |
| Izquierdo o T | Linterna |
| F | Destello |
| Derecho o G | Tirar una lata |
| E | Esconderse, salir, poner los fusibles |
| M | Ver lo que cree la criatura |
| P / N / R | Piloto automático / otro sótano / empezar de nuevo |

## El piloto automático (`Worker.cs`)

Conoce el plano y los objetos, pero solo sabe dónde está la criatura cuando oye sus pasos o la ve. Sale vivo en 17 de 24
noches. El mismo piloto sin cuidado, que va directo de fusible en fusible, sale en 10.

## Pruebas

Nueve: todo sótano se puede recorrer y tiene lo necesario; la creencia nunca pierde a quien anda sin ser visto; mirar vacía
lo visto pero no las taquillas; correr se oye desde más lejos; la lata atrae; la linterna delata; el destello solo ciega de
frente; abre la taquilla de la que sospecha; el piloto cuidadoso sale más veces.
