# 23 · Galley Rush (cocina cooperativa)

Escena `GR_GalleyRush` · código en `Project/Assets/23_GalleyRush`.

## Idea

La cocina de un barco, vista desde arriba. Llegan pedidos con paciencia limitada y hay que cortar, cocinar, emplatar y
servir. Se juega con un compañero controlado por la IA o con otra persona en el mismo teclado. Lo interesante es el
compañero: no sigue un guion, sino que mira lo que hay en la cocina y hace lo que falta.

## Reglas (`Kitchen.cs`)

- **Rejilla de 11×7.** Los cocineros andan de casilla en casilla y actúan sobre la estación que tienen delante. No
  atraviesan encimeras ni a los demás.
- **Un solo botón** para coger, dejar, emplatar, servir o tirar, según lo que se lleve y la estación.
- **Estaciones:**
  - cajas de ingredientes;
  - tablas, que cortan solo mientras alguien trabaja en ellas;
  - fogones, que cocinan solos en 4 s y queman la carne 5 s después;
  - pila de platos, ventanas de servicio y cubo de basura.
- **Platos:** solo admiten ingredientes listos que quepan en alguna receta. Así un plato nunca queda imposible de
  terminar.
- **Pedidos:** uno nuevo cada 11 s, o al instante si no queda ninguno, con un máximo de 4. Pagan una propina
  proporcional a la paciencia que les quede. Si se agota, se van y cuestan 10 puntos.

## La tripulación (`Crew.cs`)

En cada paso se rehace el plan desde cero:

1. **Emparejar.** Los pedidos se recorren del más urgente al menos urgente. A cada uno se le asigna el plato más lleno
   que aún pueda llegar a ser esa receta, y luego los ingredientes sueltos más avanzados. Da igual quién los
   dejara, y por eso aprovecha lo que empieza el jugador.
2. **Lo que falta es trabajo.** Cada cocinero libre toma lo más urgente que pueda alcanzar: servir, salvar la carne,
   cortar, emplatar, llevar comida cruda a una estación libre, coger un plato o traer un ingrediente.
3. **Reservar.** Lo que uno elige deja de estar disponible para los demás, así que nadie repite una tarea.
4. **No saturar.** No se trae un ingrediente que haya que trabajar si no hay tabla o fogón libre para él.

### El baile del pasillo

En la primera versión, con la semilla 4, dos cocineros se encontraban de frente y se apartaban a la vez hacia el mismo
lado, una y otra vez, hasta perder cuatro pedidos. Ambos calculaban su ruta con la posición actual del otro. Ahora
cada ruta evita la casilla a la que **va** el otro, no la que ocupa, y la simetría se rompe. Hay un test con esa semilla.

## Demo

- **Jugador 1:** WASD, `Espacio` para interactuar y `E` para cortar.
- **Jugador 2 (opcional):** flechas, `Intro` y `Mayús derecha`.
- Sobre cada cocinero de la IA se lee la tarea que ha reservado.
- Los turnos duran 3 minutos. `R` empieza otro y `P` activa el piloto automático.

## Tests (`Prototypes.GalleyRush.Tests`)

- Todas las estaciones se pueden alcanzar; nadie atraviesa encimeras ni compañeros.
- La carne se cocina y luego se quema; cortar exige trabajar la tabla.
- Los platos solo admiten lo que cabe en una receta; las estaciones rechazan lo que no les corresponde.
- Servir pronto paga más; los pedidos tardíos se van y restan.
- La tripulación sirve al menos 11 platos en 4 minutos con ocho semillas y pierde como mucho 2 pedidos.
- Dos cocineros puntúan más que uno.
- La IA termina una ensalada con ingredientes que otro dejó cortados.
- Dos cocineros que se cruzan en un pasillo no se atascan.
- La misma semilla repite el mismo turno.

## Idea tomada

El género de cocina cooperativa (lista de ideas propia).
