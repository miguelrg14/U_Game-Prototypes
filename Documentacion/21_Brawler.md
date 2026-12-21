# 21 · Brawler (juego de lucha uno contra uno)

Escena `BR_Brawler` · código en `Project/Assets/21_Brawler`.

## Idea

Dos luchadores propios, Vesna y Koru, con el mismo repertorio, en una azotea al atardecer. La pelea se simula en
pasos fijos de 1/60 s y sin azar. Todo lo que define el género está en datos: frames de cada golpe, alturas,
cancelaciones, movimientos con secuencias de dirección y un rival máquina con tiempo de reacción.

## Reglas (`Fight.cs`)

- **Frames de cada golpe** (`Move`): arranque, activos y recuperación, más daño, aturdimiento al acertar y al ser
  bloqueado, altura, alcance y franja vertical de la caja de golpe.
  - La caja solo existe en los frames activos.
  - El cuerpo es una caja de 0,8 de ancho, más baja al agacharse: un jab de pie pasa por encima de alguien
    agachado.
- **Alturas:**
  - un golpe **bajo** (barrido) solo se bloquea agachado;
  - uno **aéreo** solo de pie;
  - alto y medio, de las dos formas.
  - Bloquear es mantener la dirección contraria al rival.
- **Especiales con movimiento de dirección**, leídos según hacia dónde mira el luchador en los últimos 16 frames:
  - abajo, abajo-adelante, adelante + puñetazo lanza un proyectil, como mucho uno en pantalla;
  - adelante, abajo, abajo-adelante + puñetazo hace un golpe ascendente, invulnerable en sus primeros frames.
  - Si la secuencia acaba en adelante, gana el proyectil, para que andar hacia delante antes no lo cambie por el
    otro.
- **Combos:**
  - Un golpe ligero que acierta puede cancelarse en un especial o en un golpe fuerte.
  - Desde el tercer golpe, cada uno hace un 12 % menos, con un mínimo del 40 %.
- **Golpes en el aire y derribos:** golpear a alguien en el aire, o con el ascendente, lo lanza y cae derribado.
  El barrido derriba directamente. Al levantarse hay unos frames de invulnerabilidad.
- **Hit stop:** al acertar, los dos se congelan 7 frames. Lo que se pulsa durante la congelación se guarda en un
  buffer, así que las cancelaciones se pueden meter a tiempo.
- **Espacio:**
  - los cuerpos no se solapan y se empujan;
  - el escenario tiene bordes;
  - los luchadores no pueden separarse más de lo que muestra la cámara.
- **Ventaja de frames:** en cada intercambio se calcula el aturdimiento del defensor menos lo que le queda al
  atacante. Un número negativo en bloqueo significa que se puede castigar.
- **Rondas:** 60 segundos, al mejor de tres. Con el tiempo agotado gana quien tenga más vida.

## La IA (`Brain.cs`)

- **Mismos mandos:** juega con el mismo mando que una persona, pad a pad. Los especiales los teclea como secuencias
  de direcciones.
- **Retraso:** ve al rival con un retraso de *Reaction* frames (12 por defecto, unos 200 ms). La habilidad decide la
  probabilidad de reaccionar bien.
- **Lo que puede ver a tiempo:** saltos, proyectiles y golpes fallidos. Contesta un salto con el golpe ascendente,
  salta o bloquea proyectiles y castiga la recuperación de un golpe que falló.
- **Lo que no puede ver a tiempo:** casi todos los golpes normales arrancan en 4–8 frames. Por eso, de cerca, se
  pone en guardia baja por anticipación, como haría una persona.
- **Distancias:**
  - lejos: lanza proyectiles y se acerca;
  - a media distancia: se mueve adelante y atrás, tantea con patadas y a veces salta;
  - de cerca: jabs, barridos y combos que cancela cuando el primer golpe acierta.

## Demo

- **Controles:**
  - `A/D` para andar, `W` para saltar y `S` para agacharse;
  - `J`, `K` y `L` para golpe ligero, fuerte y patada (o las flechas y `Z X C`).
- **HUD:** barras de vida con daño reciente, temporizador, rondas ganadas, contador de combo e historial de
  entradas en flechas.
- **Figuras:** articuladas, con poses por estado: guardia, caminar, agacharse, salto, cada golpe según su avance,
  aturdido, derribado.
- **Efectos:** chispas de golpe y de bloqueo, temblor y cámara que sigue a los dos.
- **Cajas (`B`):** muestra cuerpos y cajas de golpe; la caja roja solo en frames activos.
- **Panel:** ventaja de frames del último intercambio, lo que «piensa» la máquina, habilidad, reacción y tabla de
  frames.
- **Piloto automático (`P`):** máquina contra máquina.

## Tests (`Prototypes.Brawler.Tests`)

- El jab acierta en rango y falla fuera.
- Mantener atrás bloquea; agacharse esquiva un jab alto.
- El barrido gana a la guardia de pie y derriba; la guardia agachada lo para. Los aéreos se bloquean de pie.
- Los movimientos de dirección se leen según hacia dónde se mira.
- Las secuencias lanzan el proyectil y el golpe ascendente, y este es invulnerable al empezar.
- Un jab que acierta se cancela en golpe fuerte, con la pulsación guardada durante el hit stop.
- Los combos largos hacen menos por golpe.
- Los cuerpos se separan y no salen del escenario.
- Un KO gana la ronda, la siguiente empieza con vida llena y dos rondas ganan el combate.
- Con el tiempo agotado gana quien tiene más vida.
- Los combates máquina contra máquina son deterministas.
- La habilidad alta gana a la baja en al menos 8 de 10 combates.
- Con habilidad máxima, la IA no recibe más de 8 de 30 jabs.

## Idea tomada

El género de lucha uno contra uno (lista de ideas propia).
