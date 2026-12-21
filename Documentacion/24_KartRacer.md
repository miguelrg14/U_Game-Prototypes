# 24 · Kart Racer (carreras de karts)

Escena `KR_KartRacer` · código en `Project/Assets/24_KartRacer`.

## Idea

Ocho karts en tres circuitos, vistos desde atrás. La demo 07 ya es una carrera con límite de agarre; esta es la versión
arcade: el derrape no es un error, sino la forma de ganar velocidad, y los objetos mantienen la carrera junta.

## Circuito (`Track.cs`)

- Una curva Catmull-Rom cerrada por unos pocos puntos, remuestreada para que todas las muestras disten lo mismo.
- Cada muestra guarda su tangente y su curvatura. Todo lo demás se expresa como **(distancia recorrida, desvío
  lateral)**.
- `Locate` busca la posición solo cerca de donde estaba el kart. Así un tramo vecino nunca se confunde con el actual y no
  hay atajos.
- El progreso suma el avance con signo: cruzar la meta marcha atrás resta y no regala vueltas.

## Conducción (`Race.cs`)

- **Girar sin derrapar** frena un poco. **Derrapar** gira más, conserva la velocidad y carga el turbo.
- **Tres niveles de turbo:** a 0,55, 1,1 y 1,8 de carga, con 0,5, 0,95 y 1,5 s de impulso. Cerrar la curva carga más
  rápido.
- La hierba reduce la velocidad a la mitad y anula la carga del derrape.
- Las barreras frenan y enderezan el kart en vez de dejarlo clavado.

## Objetos

| Objeto | Efecto |
|---|---|
| Turbo | 1,6 s de impulso, también sobre la hierba |
| Slick | Un charco detrás que hace girar a quien lo pise |
| Spark | Una chispa que sigue la carretera y busca al siguiente kart |
| Shield | Absorbe un golpe durante 8 s |
| Storm | Frena 3 s a todos los que van por delante |

Las probabilidades dependen del puesto. El líder nunca recibe Spark ni Storm, sino sobre todo defensa; los últimos
reciben Turbo y Storm. No hay ajuste oculto de velocidad de los rivales: la remontada sale solo de los objetos. El panel
muestra las probabilidades del puesto actual.

## Rivales (`Driver.cs`)

- **Dirección:** *pure pursuit* hacia un punto adelantado de la carretera, más lejano cuanto más rápido van.
- **Trazada:** hacia el interior de la curva que viene.
- **Derrape:** lo empiezan si la curva es larga y lo sueltan con el turbo máximo o al terminar la curva.
- **Objetos:** se desvían por una caja si no llevan nada, esquivan los charcos y usan cada objeto cuando sirve (el
  Turbo en recta, el Slick con alguien detrás, el Shield con una chispa cerca).

## Dibujo

Proyección en perspectiva propia sobre `ShapeBatch`:

- la carretera son cuadriláteros recortados contra el plano cercano antes de proyectar;
- los karts son cajas con descarte de caras traseras;
- todo lo que está de pie (barreras, árboles, cajas, karts) se ordena de lejos a cerca.

## Controles

`W`/`S` acelerar y frenar, `A`/`D` girar, mantener `Espacio` en una curva para derrapar y soltar para el turbo, `E` usar
el objeto, `P` piloto automático, `R` carrera nueva.

## Tests (`Prototypes.KartRacer.Tests`)

- Los circuitos no se tocan a sí mismos y ninguna curva es más cerrada que el ancho de la barrera interior.
- Localizar un punto devuelve su sitio en el circuito.
- Más carga da más turbo; la hierba anula el derrape; nadie atraviesa las barreras.
- Ir y volver sobre la meta no cuenta vueltas.
- El líder no recibe objetos de ataque y el último sí.
- La chispa sigue una curva hasta el kart de delante; el escudo absorbe un solo golpe.
- El mismo piloto es entre 2 y 3 s más rápido por vuelta si derrapa, en los tres circuitos.
- Ocho karts terminan con menos de un 25 % de diferencia.
- La misma semilla repite la misma carrera.

## Idea tomada

El género de carreras de karts (lista de ideas propia).
