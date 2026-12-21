# 26 · Five a Side (fútbol 5)

Escena `FS_FiveASide` · código en `Project/Assets/26_FiveASide`.

## Idea

Dos minutos de fútbol sala visto desde arriba, en un campo con vallas y sin fueras. Lo interesante es el **juego de
equipo**: los diez jugadores deciden solos, y tú tomas el control del que está más cerca del balón.

## El balón (`Match.cs`)

- Rueda con rozamiento constante (3,4 m/s²), así que su posición futura tiene fórmula exacta: `v·t − ½·f·t²`.
- Rebota en las vallas y pertenece a quien lo controla. Si llega a más de 16 m/s, un jugador de campo no puede pararlo:
  le rebota.
- Un golpeo nunca es exacto, y lo es menos con un rival encima.
- La entrada funciona mejor de frente que por la espalda. Fallarla deja parado al que la hace.

## Líneas de pase

`PassMargin` recorre 14 puntos entre el pasador y el receptor. En cada uno compara cuándo llega el balón con cuándo llega
cada rival. El receptor **sale a recibir**: si alcanza un punto antes que nadie, el pase es bueno.

En la primera versión el receptor esperaba quieto, y ningún compañero marcado parecía libre: había 1,3 pases por partido.

## El que tiene el balón (`TeamBrain.cs`)

Puntúa cada tiro, pase y carrera con la misma cuenta:

`valor = seguridad · valor del sitio − (1 − seguridad) · valor para el rival de donde lo cortaría`

El último término importa. Al principio la pérdida se valoraba en el destino del pase, y los pases largos imposibles
salían baratos. Al medirla donde se corta el balón, el acierto subió del 48 % al 84 %.

Conducir pierde valor con el tiempo, para que el balón circule.

## Sin balón

- **Ataque:** cada uno prueba 14 sitios alrededor de su posición y elige el que combina valor, línea de pase abierta,
  espacio libre y distancia a sus compañeros.
- **Defensa:** uno presiona y los demás marcan al rival más peligroso que quede, entre él y la portería.
- **Balón suelto:** va el primero que puede interceptarlo.
- **Portero:** se coloca en la línea entre el balón y la portería, y ante un tiro va al punto por donde cruzará.

## Controles

`WASD` o flechas para correr y apuntar, `Espacio` para pasar (o entrar, sin balón), `E` para tirar; arriba o abajo elige
el palo. `O` muestra las opciones del que tiene el balón, `V` el mapa de quién llega antes a cada zona, `P` piloto
automático y `R` partido nuevo.

## Tests (`Prototypes.FiveASide.Tests`)

- El balón rueda como predice la fórmula, no sale del campo y cada gol cuenta una sola vez.
- El margen de un pase acierta quién llega antes al balón.
- Un rival en la línea hace inseguro el pase.
- El espacio es del equipo más cercano.
- A puerta vacía se tira; con una barrera delante, no.
- Entrar sin llegar al balón cuesta tiempo.
- El equipo gana al menos 7 de 8 partidos a uno que solo corre tras el balón (58 a 4 en goles).
- Los partidos igualados parecen fútbol: 2,9 goles, 44 pases con un 84 % de acierto y 12 tiros de media.
- La misma semilla repite el mismo partido.

## Idea tomada

El género del fútbol arcade (lista de ideas propia).
