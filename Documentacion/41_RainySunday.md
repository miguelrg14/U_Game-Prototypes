# 41 · Rainy Sunday

Escena `RS_RainySunday` · código en `Project/Assets/41_RainySunday`. La idea del género viene de un juego de Sebastian Lague; las tareas, el mundo y el código son propios.

## Idea

Llueve, los padres vuelven a las seis y tres niños te quieren a la vez. Cada uno pide un juego de manos. Al final, una carta cuenta lo que pasó de verdad.

## El aire (`Air.cs`)

Cada habitación tiene una presión. Por cada puerta o ventana pasa aire según la raíz de la diferencia de presiones, y lo que entra en una habitación tiene que salir. El viento empuja en la fachada sur y tira de la norte. Se resuelve con el método de Newton, con la mitad del paso.

| Con viento de 7 m/s | Aire que pasa |
|---|---|
| Solo la ventana de los niños | 0,016 m³/s |
| Cocina y niños, en lados opuestos | 0,997 m³/s |
| Las mismas, con la puerta de los niños cerrada | 0,033 m³/s |

Una ventana abierta no hace nada; dos en lados opuestos, sí. Con las dos abiertas, la vela de la cocina dura 0,4 s.

## Los dibujos (`Strokes.cs`)

El dibujo del cristal se convierte en 48 puntos y se compara con cada modelo emparejando puntos, sin importar el orden ni el sentido de los trazos (idea de $P). La nota sale de la distancia media entre las dos nubes. En las pruebas reconoce 300 de 300 dibujos con pulso tembloroso, y el mejor garabato se queda en 0,31. El vaho vuelve en 45 segundos, así que hay que darse prisa.

## Los vasos

Un vaso lleno suena una octava más grave que vacío: el tono baja con la cuarta potencia del nivel, forma tomada de French. Dos vasos empiezan desafinados. Con todos afinados, la niña canta una melodía que crece.

## La torre (`Statics.cs`)

Cada pieza se apoya en la anterior. Para cada nivel se calcula la zona de contacto y el centro de masas de todo lo que hay encima: si el centro sale de la zona, la torre cae por ahí. La barra verde es esa distancia. La caja de zapatos y la sartén pesan más de un lado.

## El escondite

Quien se esconde se ríe de vez en cuando. El piloto automático guarda una probabilidad por escondite y la corrige con lo fuerte que suena cada risa. Así encuentra al niño en 2,04 intentos de media, frente a 4,68 al azar.

## Los niños (`Children.cs`)

Cada uno tiene atención, ánimo, confianza y paciencia, y gustos distintos. Si se quedan sin atención, piden algo; si nadie responde, hacen una trastada: abrir una ventana, pintar la pared o inundar el baño. Decir «ahora voy» da tiempo, pero es una promesa: cumplida sube la confianza y rota la baja. La misma alabanza vale menos cada vez.

## La carta (`Letter.cs`)

Cada frase guarda de qué sucesos del registro sale, y sus números se calculan con ellos. Una prueba recuenta 50 cartas. Con una tarde muy buena, la carta tiende a ser una lista de notas.

## El piloto automático (`Sitter.cs`)

Solo mueve los mismos mandos que una persona. En 10 domingos saca 81 puntos de media y 77 en el peor; no hacer nada da 26.

## Para hacer imágenes

`-rsSeed -rsBot -rsTime T -rsRun T -rsJob 0..4 -rsX -rsZ -rsYaw -rsPitch -rsStill -rsEnd -rsAir -rsOpen -rsFace N -rsKid N -rsMood -rsClean`
