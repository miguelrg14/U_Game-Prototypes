# 25 · Hoops (baloncesto callejero)

Escena `HP_Hoops` · código en `Project/Assets/25_Hoops`.

## Idea

Uno contra uno en una pista enjaulada, vista de lado. La regla central: **ningún tiro está decidido de antemano**. El
balón se lanza de verdad y el aro y el tablero, que son sólidos, resuelven.

## El tiro (`Match.cs`)

1. **Apuntado exacto.** Se calcula la velocidad que pasa por el centro del aro con un arco algo más alto que el de
   mínima energía: `v² = g·dx² / (2·cos²θ·(dx·tanθ − dy))`.
2. **Error pequeño.** Se cambia un poco la velocidad según:
   - el momento de soltar: lo ideal es el punto más alto del salto, donde la velocidad vertical es cero;
   - la distancia;
   - la mano del defensor, que cuenta el doble si está en el aire y nada si está detrás.
3. **Física.** El balón vuela con gravedad y choca con los dos puntos del aro, el tablero, el suelo y la jaula. Cuenta
   canasta si su centro cruza el aro hacia abajo.

Soltar a destiempo deja el tiro **corto**. En la primera versión soltar pronto lo dejaba largo, y resultó ser una ventaja:
los tiros largos entraban a tablero 36 de 40 veces.

Llegar al aro con el balón en la mano y a suficiente altura es un mate. Desde más de 6,6 m vale tres puntos.

## Defensa

- **Robar:** solo se puede mientras el balón bota, lejos de la mano, y si el rival lo tiene de tu lado. Darte la espalda
  lo protege. Fallar deja al ladrón parado casi medio segundo.
- **Taponar:** la mano debe tocar el balón justo después de soltarlo, o en la mano si el rival va hacia el aro.
- **Contacto:** los cuerpos no se bloquean del todo, pero chocar cuesta casi toda la velocidad.
- **Posesión:** 14 segundos.

## La máquina (`Brain.cs`)

- **Ataque:** entra hacia el aro; si nadie molesta en su punto preferido de esa jugada, se para y tira. Al llegar cerca,
  va al mate.
- **Defensa:** se coloca entre el rival y el aro, roba si ve el balón expuesto y salta a taponar.
- **Rebotes:** corre hacia donde caerá el balón, no hacia donde está.
- **Habilidad:** regula el retardo con el que ve las cosas y el error al soltar. No cambia la velocidad ni el apuntado.

## Controles

`A`/`D` correr, mantener `Espacio` para saltar y soltar arriba para tirar, `W` saltar, `E` robar. Segundo jugador:
flechas, `Intro` y `Mayús derecha`. `P` piloto automático, `R` partido nuevo.

## Tests (`Prototypes.Hoops.Tests`)

- El apuntado pasa por el centro del aro y cae hacia él desde 1 a 14 m.
- Soltar arriba mete al menos 32 de 40; pronto o tarde, 12 como mucho.
- De lejos se falla más y vale tres.
- La mano del defensor estorba más en el aire y nada desde atrás.
- Correr hacia el aro termina en mate.
- El robo exige balón expuesto y no estar de espaldas; la posesión se agota.
- Un balón suelto nunca gana energía ni sale de la jaula.
- La máquina gana a pulsaciones al azar, y con más habilidad gana al menos 16 de 20 partidos.
- Los partidos igualados tienen porcentajes de tiro, robos y tapones creíbles.
- La misma semilla repite el mismo partido.

## Idea tomada

El género de baloncesto callejero (lista de ideas propia).
