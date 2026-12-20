# 02 · Planeta diminuto

Escena `TP_TinyPlanet` · código en `Project/Assets/02_TinyPlanet`.

## Idea

El tema de la Ludum Dare 38 fue *A Small World*. Solo tomo eso: un planeta tan pequeño que se rodea en
segundos. El juego es mío: cristales que recoger, cometas que marcan dónde van a caer, tres vidas.

## Andar sobre una esfera

`SphereWalker` guarda la posición y un **rumbo** tangente.

- "Arriba" es siempre la dirección desde el centro.
- En el suelo, avanzar una distancia d es girar alrededor del centro un ángulo d / R, sobre el eje
  `arriba × dirección`. Se gira con el mismo cuaternión la posición **y el rumbo**: transporte paralelo.
  Así, andar recto sigue un círculo máximo y vuelve al inicio mirando igual (test: 1 cm de error tras
  una vuelta de 37,7 m).
- Girar es rotar el rumbo alrededor de "arriba".

## Saltos con gravedad 1/r²

En el aire la gravedad apunta al centro y vale `g (R / r)²`. Con Euler semi-implícito un salto subía un 3 %
menos de lo que da la energía. Con **Verlet de velocidad** (posición con la aceleración actual; velocidad con la
media de la actual y la nueva) el error baja del 2 % que pide el test.

Altura máxima por energía: `v²/2 = g R² (1/R − 1/(R+h))` → `h = R / (1 − v²/(2 g R)) − R`.
Con v = 8 m/s, g = 20 m/s², R = 6 m: 2,18 m, frente a 1,6 m con gravedad constante.

Velocidad de escape `√(2 g R)` = 15,5 m/s: el control deslizante del salto para en 14.

## Cometas

Salen a 26 m del centro, encima de su objetivo y algo ladeados, a 9 m/s. Una marca roja crece en el punto de
impacto. La mitad apuntan cerca del jugador. El intervalo baja de 2,2 s a 0,6 s: `lerp(2.2, 0.6, 1 − e^(−t/40))`.
Daña al jugador si está a menos de 1,6 m y a menos de 0,6 m de altura: saltar en el último momento salva. Tras
un golpe hay 1,5 s de invulnerabilidad.

## Direcciones uniformes

Para repartir cristales y cometas: un vector de tres gaussianas normalizado es uniforme en la esfera. Test: un
casquete por encima de 30° de latitud recibe un cuarto de los puntos, que es su fracción del área.

## Bot

Va al cristal más cercano que no esté bajo un cometa, huye de las marcas a punto de caer y salta si ya no llega.
En 6 semillas aguanta los 5 minutos y recoge unos 255 cristales; quieto se dura unos 17 s. Para un jugador
humano la dificultad está bien. El bot muestra que el juego se puede jugar, no que sea difícil.

## Tests (`Prototypes.TinyPlanet.Tests`)

- Una vuelta recta: siempre en la superficie y en el mismo círculo máximo, vuelve al inicio con el mismo rumbo.
- Salto: altura por energía con 1/r² (±2 %), mayor que con gravedad constante, aterriza donde despegó.
- Cometa: cae en su marca; da al jugador al lado, no al de la otra cara, no al que salta a tiempo.
- Cristal: puntúa y aparece otro a 3 m o más.
- Direcciones uniformes.
- El bot dura más del doble que quedarse quieto y recoge más de 10 cristales por partida.

## Idea tomada

Tema de la Ludum Dare 38, *A Small World* (`R20`).
