# Estados del simulador: pausa, cursor y tecla Esc

Un solo componente, `GameState` (`Assets/Scripts/GameState.cs`), decide en qué estado está el simulador. Según el estado, pausa o reanuda el tiempo de juego, muestra o bloquea el cursor y decide qué hace la tecla Esc. El resto de scripts (agarre, panel de información, ficha de registro) **no tocan** `Time.timeScale` ni `Cursor`: le piden al componente que abra o cierre su pantalla.

## Diagrama de estados

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Exploracion: se carga el escenario

    Exploracion --> Panel: [I] mirando un objeto con información
    Panel --> Exploracion: [I] o [Esc]

    Exploracion --> Ficha: [F] dentro de una zona de muestreo
    Panel --> Ficha: [F] dentro de una zona (la ficha reemplaza al panel)
    Ficha --> Exploracion: [F], [Esc] o salir de la zona

    Exploracion --> Resumen: abrir el resumen de muestras
    Resumen --> Exploracion: [Esc] o cerrar

    Exploracion --> Pausa: [Esc] (escritorio) o perder el foco
    Pausa --> Exploracion: «Reanudar» o [Esc]
    Pausa --> Controles: «Controles»
    Controles --> Pausa: «Volver» o [Esc]
    Pausa --> [*]: «Volver al menú»

    Exploracion --> PunteroLiberado: navegador: [Esc] libera el puntero o se cambia de pestaña
    Pausa --> PunteroLiberado: editor de Unity: [Esc]
    Panel --> PunteroLiberado: editor de Unity: [Esc]
    Ficha --> PunteroLiberado: editor de Unity: [Esc]
    PunteroLiberado --> Exploracion: clic
    PunteroLiberado --> Pausa: [Esc]
```

## Qué pasa con el tiempo y el cursor en cada estado

| Estado | `GameMode` | Tiempo de juego | Cursor | Qué hace [Esc] |
|---|---|---|---|---|
| Exploración | `Exploration` | Corre (`timeScale = 1`) | Bloqueado y oculto | Abre la pausa (en el navegador, lo usa el propio navegador para liberar el puntero) |
| Panel de información | `InfoPanel` | Detenido (`timeScale = 0`) | Libre y visible | Cierra el panel |
| Ficha de registro | `RecordForm` | Detenido | Libre y visible | Cierra la ficha |
| Resumen de muestras | `SampleSummary` | Detenido | Libre y visible | Cierra el resumen |
| Pausa (y Controles) | `Paused` | Detenido | Libre y visible | Desde Controles vuelve a la pausa; desde la pausa, reanuda |
| Puntero liberado (navegador y editor de Unity) | `PointerLost` | Detenido | Libre; se muestra «Haz clic para continuar» | Abre el menú de pausa |

Reglas:

- **Solo una pantalla a la vez.** Si se abre una pantalla con otra abierta (por ejemplo, la ficha con el panel abierto), la anterior se cierra primero.
- **Con la pausa abierta no se abre ninguna otra pantalla**: [I], [F] y los clics no hacen nada.
- **La acción que cierra una pantalla no cuenta como acción de juego.** El clic de «Reanudar» o el de «Haz clic para continuar» no agarra ni suelta nada.
- **Cerrar una pantalla que no está abierta no hace nada.** Así, salir de la zona con el panel abierto no reanuda el juego ni bloquea el cursor por error.
- **Perder el foco** (cambiar de pestaña o de ventana) mientras se explora pausa el juego. Si había una pantalla abierta, se queda abierta; al volver, se recupera el cursor de ese estado.
- **Volver al menú** reanuda el tiempo, libera el cursor y carga `MenuPrincipal`. Al pulsar «Empezar» otra vez, el componente se crea de nuevo, en Exploración.

## Cómo lo usan los demás scripts

```csharp
// Abrir una pantalla: devuelve false si no se puede (p. ej. con la pausa abierta).
if (!GameState.Instance.Open(GameMode.RecordForm, CerrarFormulario)) return;

// Cerrar desde el propio script (tecla propia, salir de la zona...).
GameState.Current?.Close(GameMode.RecordForm);

// ¿Se puede jugar en este cuadro? (exploración y no se acaba de cerrar nada)
if (!GameState.Instance.CanPlay) return;
```

El método que se pasa a `Open` es el que `GameState` llama al pulsar Esc o cuando otra pantalla reemplaza a esta: tiene que ocultar la interfaz.

Scripts adaptados:

| Script | Cambio |
|---|---|
| `PlayerInteractor` | Abre y cierra el panel con `Open`/`Close`; solo agarra y suelta si `CanPlay`. Ya no gestiona Esc, el tiempo ni el cursor. |
| `HUDController` | `CloseInfoPanel` solo oculta el panel; ya no toca el cursor. |
| `FormularioUIToolkitController` | Abre y cierra la ficha con `Open`/`Close`; al salir de la zona solo la cierra si estaba abierta. Oculta la pista [F] fuera de Exploración. |
| `Movement` | Ya no bloquea el cursor al empezar. |
| `PauseMenu` (nuevo) | Menú de pausa, panel de controles y aviso «Haz clic para continuar». Lo crea `GameState`, por código. |

`GameState` se crea solo, por código, la primera vez que lo pide `PlayerInteractor`: no hay que añadirlo a ninguna escena. Si la escena no tiene `EventSystem` (las del juego no lo tienen), lo crea, porque los botones del menú de pausa lo necesitan.

El **resumen de muestras** todavía no existe como pantalla. El estado `SampleSummary` ya está previsto: cuando se cree, tiene que abrirse con `GameState.Instance.Open(GameMode.SampleSummary, Cerrar)` y avisar al cerrarse con `Close`.

## Navegador (WebGL)

En el navegador, Esc lo usa el propio navegador para liberar el puntero, y el juego no puede impedirlo. Por eso, en la versión web:

1. Si el puntero deja de estar bloqueado durante la exploración (más de 0,3 s), el juego pasa a **Puntero liberado**: se detiene y aparece «Haz clic para continuar».
2. Un clic vuelve a Exploración y el navegador bloquea el puntero de nuevo (el navegador exige un clic para hacerlo).
3. Pulsar Esc en ese aviso abre el menú de pausa.

Al empezar la partida en el navegador también aparece «Haz clic para continuar», porque el navegador no deja bloquear el puntero hasta el primer clic.

## Editor de Unity

En el editor, Esc siempre suelta el ratón, y el juego no puede volver a capturarlo por código: hace falta un clic en la vista *Game*. Por eso, en el editor, cuando Esc cierra la pausa, el panel o la ficha, no se vuelve directamente a Exploración: aparece «Haz clic para continuar», y el clic devuelve el juego a Exploración con el ratón capturado.

Reanudar con el botón «Reanudar» o cerrar el panel con [I] y la ficha con [F] sí vuelve directamente a Exploración, porque no se pulsa Esc. En la versión de escritorio, Esc no suelta el ratón, así que allí siempre se vuelve directamente.

## Verificación

Seis situaciones que deben funcionar sin que el juego se quede congelado ni el cursor desaparezca:

| # | Situación | Resultado esperado |
|---|---|---|
| 1 | Abrir el panel [I] y luego la ficha [F] dentro de una zona | El panel se cierra y se abre la ficha. Al cerrar la ficha, el juego corre y el cursor se bloquea. |
| 2 | Salir de la zona con la ficha abierta | La ficha se cierra y se vuelve a Exploración. |
| 3 | Salir de la zona con el panel abierto | El panel sigue abierto, el juego sigue detenido y el cursor visible. Se cierra con [I] o [Esc]. |
| 4 | Pulsar [Esc] en cada estado | Se cumple la columna «Qué hace [Esc]» de la tabla. |
| 5 | Cambiar de pestaña (o Alt+Tab) y volver | Desde Exploración: pausa en escritorio, «Haz clic para continuar» en el navegador. Desde una pantalla: sigue abierta, con el cursor visible. |
| 6 | «Volver al menú» y pulsar «Empezar» de nuevo | El menú tiene cursor libre; la nueva partida empieza en Exploración, con el tiempo corriendo y el cursor bloqueado. |
