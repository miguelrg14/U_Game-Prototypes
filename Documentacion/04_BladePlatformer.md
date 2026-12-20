# 04 · Plataformas 2.5D con espada

Escena `BP_BladePlatformer` · código en `Project/Assets/04_BladePlatformer`.

## Idea

*Swordface 2.5D* de Lague es un plataformas con espada. Tomo el género; el controlador, los enemigos, el nivel y
el código son míos. La lógica es 2D sobre tiles y se dibuja con bloques 3D y una cámara en perspectiva (de ahí
el 2.5D), con torres al fondo para dar profundidad.

## Colisión por tiles

`Body.Move` mueve primero en x y luego en y. Si la caja acaba dentro de un tile sólido, retrocede hasta el borde
del tile y anula la velocidad de ese eje. Test: 40 s de entradas aleatorias (correr, saltar, dash, atacar)
sin acabar nunca dentro de una pared.

## Salto

- Se diseña por altura: `v = √(2 g h)` con h = 3,2 m y g = 42 m/s².
- Integración exacta para gravedad constante: la posición avanza con la media de la velocidad antes y
  después del paso. La altura máxima sale al 2 %.
- Soltar el botón mientras sube multiplica la gravedad por 2,6: salto corto. El test compara la altura de un
  toque de 7 pasos con su fórmula, `v₀t − gt²/2 + v₁²/(2·2,6·g)` (±3 %).
- **Coyote time** 100 ms: se puede saltar un poco después de salir del borde (test: a 60 ms sí, a 200 ms no).
- **Buffer** 120 ms: un salto pulsado justo antes de aterrizar cuenta.

## Dash

0,15 s a 22 m/s, sin gravedad y sin poder recibir daño; uno en el aire hasta volver a tocar suelo. Test:
recorre 3,3 m (±1 cm) sin bajar.

## Espada

Tres fases con su propio reloj: 50 ms de preparación, 100 ms activa y 180 ms de recuperación. Solo golpea
en la fase activa, solo delante y una vez por enemigo y tajo (cada tajo lleva un número). Al golpear hay unos
fotogramas de pausa (*hit-stop*) y la cámara tiembla.

## Enemigos

- **Walker**: patrulla y gira en paredes y bordes (test: recorre su plataforma entera sin caerse en 30 s).
- **Charger**: si ve al jugador a su altura a menos de 7 m, tiembla 0,5 s y carga a 12 m/s.
- **Hopper**: salta hacia el jugador cada 1,4 s.

Tocar a un enemigo quita una vida, empuja y da 1 s de invulnerabilidad.

## Nivel generado y comprobado

Dibujé el primer nivel a mano y no había forma de saber si era pasable. Ahora se construye desde un perfil de
alturas (tramos con altura y contenido): cada escalón sube como mucho un tile y cada hueco mide 3, dentro de un
salto. Un bot sencillo (correr, saltar ante pared, hueco o pinchos, atacar lo que tenga delante) lo termina en
12,4 s con 2 enemigos derribados y 2 vidas: es un test.

## Tests (`Prototypes.BladePlatformer.Tests`)

- Salto completo a 3,2 m (±2 %), aterriza exacto; toque según su fórmula (±3 %).
- Coyote time: 60 ms sí, 200 ms no.
- Dash: distancia exacta, sin caer, uno en el aire.
- Nunca dentro de una pared con entradas aleatorias.
- Espada: delante, tras la preparación, una vez por tajo.
- Contacto: una vida y un momento de invulnerabilidad.
- Walker: patrulla sin caerse.
- El bot termina el recorrido.

## Idea tomada

Sebastian Lague, *Swordface 2.5D* (`R40`).
