# 39 · Home Made (una casa se juzga viviendo en ella)

Escena `HM_HomeMade` · código en `Project/Assets/39_HomeMade`.

## Idea

Un constructor de casas con dos habitantes, Ada y Bruno. No hay reglas de decoración escritas. Cada cambio se prueba viviendo dos
días enteros en la casa, sin pantalla, y la nota sale de cómo les ha ido.

## El plano (`House.cs`)

La parcela son 18 × 14 casillas de un metro. Los muros no ocupan casillas: están **en las aristas**, y cada una puede ser nada, muro,
puerta o ventana, con una pintura por cada lado.

`Survey` inunda desde el borde de la parcela. Lo que el agua no alcanza es interior, y cada parte cerrada es una habitación. Una puerta
separa habitaciones y un hueco sin puerta las une. El nombre de cada una sale de lo que hay dentro.

`Fits` es la única regla de colocación: ni encima de otra cosa, ni atravesando un muro, ni delante de una puerta. Los cuadros piden un
muro entero detrás. La usan el jugador, el arquitecto y la lectura del texto guardado.

## Los habitantes (`Life.cs`)

Cinco necesidades que bajan con el tiempo. Cada mueble dice qué da y en cuántos minutos. Para cada oferta se calcula cuánto mejor
estarían y se divide por los minutos de hacerla **y de llegar**. Gana la mejor.

- Comer es una cadena: nevera, cocina, silla. Cada tramo se camina, así que la distancia entre ellas se paga a diario.
- La televisión pide un asiento en la misma habitación, delante y mirando hacia ella.
- El baño lo usa uno cada vez si está en una habitación cerrada.
- A trabajar entre las 9 y las 17. Vuelven con más dinero si están contentos.

`Life.Run` mueve a los personajes en pantalla y `Life.Judge` usa el mismo código para poner la nota. Las distancias desde cada casilla se
calculan una vez y se guardan hasta que cambia un muro o un mueble. Con eso, vivir dos días cuesta unos 4 ms.

## El arquitecto (`Architect.cs`)

Recocido simulado sobre la casa real: mueve, gira o intercambia algo, comprueba que se puede llegar a todo, vive dos días y se lo queda
si la nota sube. Solo los adornos cambian de habitación. En las pruebas, 500 intentos suben la media de seis casas de 71,6 a 73,9.
En pantalla trabaja 9 ms por fotograma.

## Lo que se ve (`Shell.cs`, `HomeMade-Body.shader`)

- **Corte.** Un muro se recorta si hay una habitación detrás de él vista desde la cámara. Al girar se vuelve a decidir.
- **Tejado.** La altura en cada punto es su distancia al borde. Solo con eso salen limas, cumbreras y encuentros en cualquier planta.
- **Lámparas.** Un mapa pequeño del plano guarda la luz de cada lámpara, que se detiene en los muros y pasa por puertas y ventanas.
  También guarda la sombra de los rincones y lo pisada que está cada casilla.
- **Sol.** Una malla invisible con los muros enteros y el techo da sombra siempre, aunque en pantalla estén recortados.

## Límites

Una sola planta, y muros siempre a escuadra. Nadie se estorba al andar: se cruzan sin chocar.
