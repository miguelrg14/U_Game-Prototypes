# 22 · Beat Runner (corredor rítmico con tus canciones)

Escena `RB_BeatRunner` · código en `Project/Assets/22_BeatRunner`.

## Idea

Un corredor de tres carriles cuyo recorrido sale de la música. La demo escucha las muestras de la canción y averigua
tres cosas: dónde empiezan los sonidos, a qué tempo va y dónde cae el pulso. Con eso coloca obstáculos y orbes. Funciona
con tres pistas sintetizadas por la propia demo y con cualquier WAV, OGG o MP3 que se ponga en la carpeta `Songs`.

## Análisis (`Analysis.cs`)

- **Preparación:** se mezcla a mono y se baja a 22 050 Hz, promediando las muestras para que los agudos no se
  doblen.
- **Espectros:** ventanas de 1024 muestras con avance de 512 (23 ms), ventana de Hann y FFT radix-2 propia. Se usa la
  magnitud en escala logarítmica.
- **Flujo espectral:** la suma de lo que crece cada frecuencia respecto a la ventana anterior, solo los aumentos.
  Se calcula para todo el espectro, para graves (< 150 Hz, bombos) y para agudos (> 2 kHz, cajas y platillos).
- **Onsets:** máximos locales que superan 1,5 veces la media de su entorno más un margen.
  - El tiempo se sitúa a tres cuartos de la ventana, que es donde crece más rápido un sonido que entra por el
    extremo de la ventana de Hann.
  - Se guarda también el centroide espectral, es decir, lo brillante que es el sonido.
- **Tempo:** autocorrelación del flujo leída como un peine. El pulso verdadero coincide consigo mismo a 1, 2, 3 y 4
  pulsos; un tempo equivocado solo en alguno. Se recorren tempos de 60 a 200 bpm en pasos de 0,25 con lags
  fraccionarios y una ligera preferencia por los cercanos a 120. Así no se lee una canción a mitad, doble o 2/3 de
  su velocidad, un fallo que tenía la primera versión con 140 bpm.
- **Fase:** el desfase cuya rejilla de pulsos recoge más flujo de todo el espectro y de graves.

## Recorrido (`Chart.cs`)

- **Obstáculos:**
  - los golpes graves fuertes cerca de la rejilla (a corcheas) son **vallas** que hay que saltar;
  - los agudos fuertes son **barras** por debajo de las que hay que deslizarse.
  - Se colocan primero los más fuertes y nunca hay dos a menos de 0,42 s.
  - Si dos seguidos caen en el mismo carril muy juntos, el segundo cambia de carril.
- **Orbes:** el resto de onsets, ajustados a corcheas. El carril sale del brillo (grave, medio, agudo) y nunca salta
  más de un carril desde el orbe anterior. Ningún orbe cae encima de un obstáculo.
- **Inicio:** los primeros 2,5 s quedan libres.

## Reglas y bot

- **Runner:** cambia de carril al instante; salto y deslizamiento duran 0,5 s. Cada nota se juzga al pasar:
  - un orbe cuenta si estás en su carril;
  - una valla necesita estar en el aire en ese instante;
  - una barra, estar deslizándose;
  - o basta con estar en otro carril.
- **Puntuación:** multiplicador por combo cada 10, hasta ×4. Hay 10 corazones.
- **Bot:** lee por adelantado. Salta o se desliza 0,18 s antes de un obstáculo en su carril y se mueve hacia el
  siguiente orbe si ese carril no tiene un obstáculo cerca.

## Demo

- **Escena:** carretera en perspectiva, más pequeña cuanto más adelante en el tiempo, sobre un horizonte.
- **Pulso:** las líneas de pulso salen del tempo y la fase detectados. La de cada compás es más brillante.
- **Horizonte:** el espectro en directo de la canción (`GetSpectrumData`) forma el perfil de la ciudad, y el sol
  late con el pulso.
- **Reloj:** la demo lleva su propio reloj y lo ajusta al tiempo del `AudioSource`. Un deslizador compensa la
  latencia de audio. Hay un segundo de cuenta atrás.
- **Canciones:** tres pistas incorporadas, generadas por `Synth` (bombo con caída de tono, caja, platillos, bajo
  y arpegio, con intro, cuerpo y pausa). Para usar las propias:
  - pon WAV, OGG o MP3 en la carpeta `Songs` junto al proyecto o la build;
  - pulsa *Rescan*.
  - Cada canción se carga con `UnityWebRequestMultimedia` y se analiza en otro hilo al elegirla.
- **Fin:** pantalla de resultados con nota, orbes, golpes y mejor combo.
- **Piloto automático (`P`):** el bot recorre las canciones una tras otra.

## Tests (`Prototypes.BeatRunner.Tests`)

- La FFT coincide con una DFT directa.
- Unos clics conocidos se detectan con menos de 30 ms de error y sin ecos.
- Remuestrear conserva la duración.
- El tempo de pistas sintetizadas a 96, 120 y 140 bpm se encuentra con ±2 bpm, y la rejilla cae sobre los
  bombos.
- Los bombos aparecen en la banda grave y sobre el pulso.
- El recorrido es legible: obstáculos separados, ningún orbe sobre un obstáculo y nada en los primeros segundos.
- Las vallas piden salto y las barras deslizarse; cambiar de carril también vale.
- El bot recorre tres canciones sin un solo golpe y recoge al menos el 90 % de los orbes.
- El sintetizador es determinista y no satura.

## Idea tomada

El género de corredor rítmico, con las canciones del usuario (lista de ideas propia).
