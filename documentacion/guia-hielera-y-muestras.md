# Guía: hielera, etiquetas y entrega en el laboratorio

> Simulador de Biorremediación — paso previo a la Práctica 2
> Rama de trabajo: `feat/hielera-y-muestras`

Los scripts ya están escritos. Esta guía cubre lo que falta: crear la rama, montar la hielera en Unity, probarla y subirla.

## 1. Crear la rama

Con Unity **cerrado**, en una terminal abierta en la raíz del repositorio (`Biorremediacion_UTPL`):

```powershell
git status
```

Debe decir `On branch main`. Luego:

```powershell
git switch -c feat/hielera-y-muestras
```

Los cambios sin guardar en Git (el laboratorio, los modelos y los scripts) pasan solos a la rama nueva. `main` queda como estaba. **No uses `git stash`, `git restore` ni `git reset`**: podrías perder ese trabajo.

## 2. Abrir Unity y revisar la consola

1. Abre el proyecto con Unity 6000.0.38f1 y espera a que termine de importar.
2. Abre *Window > General > Console*. No debe haber errores en rojo.
3. Unity crea los archivos `.meta` de los tres scripts nuevos (`SampleStorage`, `SampleLabel`, `SampleCooler`). Tienen que subirse junto con ellos.

## 3. Crear el objeto `Hielera`

Abre `Assets/Scenes/SampleScene`.

1. *GameObject > Create Empty*. Llámalo `Hielera`. Posición `0, 0, 0`, rotación `0, 0, 0`, escala `1, 1, 1`.
2. Arrastra `Prefabs(Not Available)/Object_Interactable/hieleraColor` **dentro** de `Hielera` y pon:

   | Campo | X | Y | Z |
   |---|---|---|---|
   | Position | 0.263 | -0.125 | -0.081 |
   | Rotation | 0 | 0 | 0 |
   | Scale | 0.6 | 0.6 | 0.6 |

   Con esto, el centro de la base queda en el origen de `Hielera`. La escala es 0.6 porque las botellas del juego son unas tres veces más grandes que las reales.
3. Clic derecho sobre `hieleraColor` > *Prefab > Unpack Completely*. Sin esto, Unity no deja mover la tapa.

## 4. Montar la tapa

1. Clic derecho sobre `hieleraColor` > *Create Empty*. Llámalo `PivoteTapa`: posición `-0.994, 1.226, 0.136`, rotación `0, 0, 0`, escala `1, 1, 1`.
2. Arrastra `tapa` dentro de `PivoteTapa`. No debe moverse de su sitio.
3. Prueba: pon la rotación Z de `PivoteTapa` en `-90`. La tapa debe cerrarse sobre el cuerpo. Vuelve a dejarla en `0`.

**Corregir la tapa:** el modelo tiene las caras de `tapa` al revés, así que cerrada parece que no hay tapa. Hay dos formas de arreglarlo:

- **En Unity:** selecciona `hieleraColor.fbx` > pestaña *Materials* > *Extract Materials* (elige una carpeta). Abre el material `plastico_hielera` y pon *Render Face* en *Both*.
- **En Blender:** selecciona `tapa`, entra en modo edición, pulsa **A** y luego **Shift + N**, y vuelve a exportar el FBX con el mismo nombre. Hazlo antes de la sección 3, porque un objeto desempaquetado con otra estructura no se actualiza solo.

## 5. Montar la pantalla

1. Clic derecho sobre `hieleraColor` > *3D Object > Text - TextMeshPro*. Llámalo `TextoPantalla`.
2. Posición `0.215, 0.715, 0.582`, rotación `0, -90, 0`, escala `1, 1, 1`.
3. En *Rect Transform*: Width `0.4`, Height `0.28`.
4. En el texto: Font Size `1`, alineación al centro (horizontal y vertical) y un color que contraste.

Si el texto no se ve, súbele un poco la X (por ejemplo, `0.23`).

## 6. Añadir los componentes

En el objeto raíz `Hielera`:

1. **Box Collider**: Center `0, 0.33, 0`; Size `0.77, 0.66, 1.09`. *Is Trigger* desmarcado.
2. **Sample Cooler**:

   | Campo | Valor |
   |---|---|
   | Screen Text | `TextoPantalla` |
   | Lid Pivot | `PivoteTapa` |
   | Lid Open Rotation | `0, 0, 0` |
   | Lid Closed Rotation | `0, 0, -90` |
   | Carry Offset | `0, -0.95, 1.2` |
   | Facing Rotation | `0, 90, 0` |

**No** añadas `Interactable`, `ReturnToOrigin` ni `Rigidbody`.

## 7. Crear el prefab y colocarlo

1. Arrastra `Hielera` a `Assets/Prefabs Available`.
2. Coloca cinco copias en `SampleScene`, una por mesa de herramientas, todas con rotación `0, 90, 0`:

   | Mesa | X | Y | Z |
   |---|---|---|---|
   | `Cube (1)` | 5.92 | 31.95 | 104.33 |
   | `Cube (2)` | 75.33 | 32.88 | 140.21 |
   | `Cube (2)` (la otra) | -80.20 | 32.55 | 120.64 |
   | `Cube (3)` | 139.72 | 34.50 | -58.79 |
   | `Cube (4)` | 3.90 | 69.36 | 3.73 |

   Las posiciones se calcularon a partir de la escena. Si alguna queda encima de una herramienta, muévela con la vista *Scene*.
3. Guarda con **Ctrl + S**.

A las botellas y a la escena del laboratorio no hay que añadirles nada.

## 8. Probar

Abre `MenuPrincipal`, pulsa *Play* y luego *Empezar*.

| # | Qué hacer | Qué debe pasar |
|---|---|---|
| 1 | Mirar el botón de arriba a la derecha | Dice «Laboratorio: sin muestras» y [L] no hace nada |
| 2 | Ponerte los guantes y tomar una botella | Te pide etiquetarla con [E] |
| 3 | Sumergir la botella **sin** etiqueta | No se llena |
| 4 | Pulsar [E] | La botella se acerca a la cámara con una etiqueta blanca: código, zona, fecha y hora. Luego vuelve a la mano. La zona es siempre la más cercana |
| 5 | Con la etiqueta de una zona, ir a otra y sumergir la botella | No se llena y avisa de qué zona es el agua |
| 6 | Pulsar [E] ahí mismo | La etiqueta cambia a esa zona y la botella se llena |
| 7 | Clic en la hielera con la botella en la mano | La tapa se abre y se cierra, la botella desaparece y marca 1/5 |
| 8 | Intentar guardar otra de la misma zona | Avisa de que ya hay una y no la guarda |
| 9 | Pulsar [L] | Llegas al laboratorio con la hielera en las manos |
| 10 | Clic sobre un mesón | La hielera queda apoyada ahí |
| 11 | Pulsar [L] dos veces (volver y regresar) | La hielera sigue en el mismo mesón |
| 12 | Volver al menú y empezar otra partida | La hielera está vacía |

### Probar la libreta de campo

La propuesta pide medir cada parámetro dos veces. No hay que montar nada en Unity: las lecturas se anotan con [R] y se ven al lado de la ficha.

| # | Qué hacer | Qué debe pasar |
|---|---|---|
| 1 | Con el multiparámetro en la mano, sumergir la sonda de oxígeno | La pantalla muestra O2, y arriba te pide anotar la lectura 1 con [R] |
| 2 | Pulsar [R] dos veces seguidas | Solo se anota una y te pide sacar la sonda |
| 3 | Sacar la sonda, volver a sumergirla y pulsar [R] | Se anota la lectura 2 y te dice que cambies de sonda |
| 4 | Repetir con las sondas de pH y conductividad | Igual, con un valor cada una |
| 5 | Pulsar [F] dentro de la zona | A la derecha de la ficha está la libreta con las dos lecturas y el promedio de pH, oxígeno y conductividad. Temperatura del agua, saturación y turbiedad dicen «No medida» |
| 6 | Pulsar [F] en otra zona | La libreta de esa zona está vacía |
| 7 | Volver al menú y empezar otra partida | Todas las libretas están vacías |

### Si algo falla

| Problema | Solución |
|---|---|
| La tapa se abre al revés | *Lid Closed Rotation* en `0, 0, 90` |
| La hielera tapa la vista | Baja la Y o sube la Z de *Carry Offset* |
| La hielera sale de lado | Cambia la Y de *Facing Rotation* (`0`, `90`, `180` o `270`) |
| No se puede dejar en un mesón | Ese mesón no tiene collider: añádele un *Box Collider* |
| [L] funciona sin muestras | No hay ninguna `Hielera` con *Sample Cooler* en `SampleScene` |

Los cambios hechos durante *Play* se pierden al parar: anota los valores y ponlos después en el prefab.

## 9. Guardar en Git

Cierra Unity. Los commits se separan por tema para que sean fáciles de revisar.

```powershell
git status
```

**Commit 1: el laboratorio y los modelos**

```powershell
git add "simulador/Biorremediacion_UTPL/Assets/3D Laboratory Environment with Appratus" "simulador/Biorremediacion_UTPL/Assets/3D Laboratory Environment with Appratus.meta" "simulador/Biorremediacion_UTPL/Assets/Prefabs Available/*.fbx" "simulador/Biorremediacion_UTPL/Assets/Prefabs Available/*.fbx.meta" "simulador/Biorremediacion_UTPL/Assets/Prefabs Available/Spot Light.prefab" "simulador/Biorremediacion_UTPL/Assets/Prefabs Available/Spot Light.prefab.meta" "simulador/Biorremediacion_UTPL/Assets/Scenes/Laboratory Scene.unity" "simulador/Biorremediacion_UTPL/Assets/Scenes/Laboratory Scene.unity.meta" "simulador/Biorremediacion_UTPL/Assets/Scenes/DemoScene.unity" "simulador/Biorremediacion_UTPL/ProjectSettings/EditorBuildSettings.asset"
```

```powershell
git commit -m "feat: escena del laboratorio y modelos de la practica 2"
```

**Commit 2: los scripts**

```powershell
git add simulador/Biorremediacion_UTPL/Assets/Scripts
```

```powershell
git commit -m "feat: etiquetas, hielera y entrega de muestras"
```

**Commit 3: el prefab y la escena**

```powershell
git add "simulador/Biorremediacion_UTPL/Assets/Prefabs Available/Hielera.prefab" "simulador/Biorremediacion_UTPL/Assets/Prefabs Available/Hielera.prefab.meta" simulador/Biorremediacion_UTPL/Assets/Scenes/SampleScene.unity
```

```powershell
git commit -m "feat: hieleras en las mesas de muestreo"
```

**Commit 4: la documentación**

```powershell
git add documentacion
```

```powershell
git commit -m "docs: guia de la hielera y las muestras"
```

Vuelve a ejecutar `git status`. Si queda algo, revisa qué es antes de añadirlo: Unity a veces modifica archivos que no tocaste.

## 10. Subir la rama y abrir el pull request

```powershell
git push -u origin feat/hielera-y-muestras
```

En GitHub, abre el *pull request* con base `main`. Necesita al menos una aprobación. En la descripción, pon qué cambia y la tabla de pruebas de la sección 8.

Mientras esté abierto, avisa al equipo de que **no modifiquen `SampleScene`**: los conflictos en escenas de Unity son difíciles de resolver.

## 11. Después: la Práctica 2

Cuando esta rama esté en `main`, crea otra (por ejemplo, `feat/practica2-pesaje`). Haz un paso a la vez, empezando por **preparar las soluciones** (paso 2 de la propuesta), porque ya están los modelos de frasco de cobre, micropipeta, puntas y balones. Falta la piseta, que puede ser un cilindro provisional. Para pesar la levadura todavía faltan la balanza, la luna de reloj y la cuchara.

Al colocar los modelos 01 a 13 en el laboratorio:

- Usa escala `1`: tienen el mismo tamaño que los muebles de la escena. El frente de `01_Meson` mira hacia Z positivo.
- Ninguno trae collider: añade un *Box Collider* a cada objeto con el que se interactúe y a los muebles.
- `08_Erlenmeyer`: desactiva `Suspension_levadura` al empezar. Ocupa el mismo sitio que `Liquido.001` y se muestra al añadir la levadura.
- `11_Micropipeta`: trae la punta puesta. Desactiva `Punta` y las `Estria` hasta que el estudiante coloque una.

Antes, confirma con el tutor:

- ¿Las muestras de campo solo dan contexto? La propuesta usa una solución estándar de cobre de 1000 ppm.
- Para 15 ppm hacen falta **1500 µL**, no los 1000 µL que indica la propuesta (C1V1 = C2V2).
- La micropipeta modelada es de 1000–5000 µL y no puede medir 500 µL.
- La propuesta pide 4 matraces, balones y tubos, pero hay 3 concentraciones. ¿El cuarto es un blanco?
- El color final «transparente» no concuerda con una remoción del 10 al 15 %.
