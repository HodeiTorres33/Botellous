# Botellous

Juego de plataformas y acción en 2D hecho en Unity para PC y Android.

## Controles

| Acción | PC | Android |
|---|---|---|
| Andar | A / D | Botones táctiles de izquierda y derecha |
| Saltar | W | Botón de saltar |
| Atacar | Clic izquierdo | Botón de atacar |
| Recoger objetos / interactuar | Mantener E | Botón de interactuar |
| Pausa | Esc | Botón de pausa |

## Partida (GameManager común)

`Assets/Comun/Scripts/GameManager.cs` se crea solo al arrancar el juego (no hay que ponerlo en ninguna escena) y se encarga de:

- **Dificultad** (Fácil / Normal / Difícil): se elige con el botón de abajo a la izquierda de la portada. Cambia el daño que recibe el jugador y la vida del jefe.
- **Volumen**: se guarda entre partidas. Se cambia en Opciones o en el menú de pausa.
- **Tiempo, muertes y récords** por dificultad (solo cuentan las partidas empezadas con *Jugar*).
- **Sin checkpoints**: si mueres en cualquier nivel (o das a Reiniciar en la pausa) vuelves al nivel 1 y la partida empieza de cero (tiempo a cero y sin la daga).
- **Transiciones**: fundido a negro con el nombre del nivel. Para cambiar de escena usad `GameManager.CargarEscena("Nombre")`.
- Pantalla de **HAS MUERTO**, mensajes en pantalla (`GameManager.Mensaje`) y parón al golpear (`GameManager.Paron`).

Sonidos comunes: `Sonido.Play("Sonidos/salto")` carga clips de cualquier carpeta `Resources`.
