# 34 · Yes, Speaker (gobernar con dos respuestas)

Escena `YS_YesSpeaker` · código en `Project/Assets/34_YesSpeaker`.

## Idea

El género de gobernar deslizando cartas. El mundo es propio: una ciudad sobre el lomo de una bestia que no deja de andar. Cada día
alguien pregunta algo y el portavoz contesta una de dos cosas. Bestia, grano, gente y moneda no pueden vaciarse ni desbordarse.
Los puntos bajo los dibujos dicen **cuánto** va a cambiar cada una, nunca hacia dónde.

## La historia es un texto (`Resources/YesSpeaker-Story.txt`)

```
@toll Weigher | - | 2
Three carts want to ride with us as far as the next city...
< Let them on : coin+10 promise crates 4
> Let them walk : coin-3 people+3
```

Cabecera: nombre, quién habla, cuándo puede salir y con qué frecuencia. Las condiciones miran medidas, día, mandato, terreno y
marcas (`tooth`, `!asked_way`). Las respuestas suman, ponen o quitan marcas, llaman a otra carta (`next`), la prometen para dentro
de unos días (`promise`), cambian de terreno o acaban la historia.

`Deck.cs` no acepta una historia con cabos sueltos: una carta que llama a otra que no existe, una marca que nadie pone o un final
sin escribir dan un error **con su línea**.

## La ciudad (`City.cs`)

- Lo prometido sale el primero, en su día. La cinta de la derecha avisa.
- Ninguna carta vuelve antes de una semana, y cuanto más tiempo lleva sin salir, más probable es.
- Cada respuesta pesa más que la del día anterior (`1,35 + 0,018 · día`). Sin eso, quien equilibra bien no perdía nunca.
- Al caer el portavoz se queda todo lo demás: marcas y promesas pasan al siguiente. Tres de los once finales necesitan esa memoria.

## Censo (`Minds.cs`)

2400 mandatos por cada forma de contestar:

| Quién contesta | Días de media | Lo que más acaba con él |
|---|---|---|
| Una moneda | 21 | Ruina, 23 % |
| El que quiere gustar | 8 | Demasiado querido, 82 % |
| El que equilibra | 75 | Ruina, 33 % |
| El curioso | 63 | Hambre, 25 %; un final bueno, 27 % |

Las 68 cartas salen en algún mandato. Decir que sí a todos es el peor plan.

## Dibujo

Todo son formas planas: diez retratos hechos con las mismas piezas, y la bestia de seis patas que apoya cada una dos tercios del
paso. La ciudad cuenta su estado sin números: las casas crecen con la gente, las aspas giran con el grano, las chimeneas y las
ventanas dependen de la moneda y la cabeza baja si la bestia está mal. Lo decidido se queda a la vista: el árbol, el templo, la cría.
