# Correcciones de las sondas

> Simulador de Biorremediación — Versión WebGL
> Errores de las sondas (pH, O2 y Conductividad) registrados en [errores.md](errores.md) y cómo se corrigieron.
> La mayor parte de la corrección está en el commit `4ccadfa` (*fix: resaltado al apuntar, agarrador, lecturas de las 3 sondas y retorno al origen*), integrado en `main` con el PR #6. El muestreo periódico del error 3 se añadió después en `WaterProbe.cs`.

## Resumen

| Error | Descripción | Estado |
|---|---|---|
| [2](errores.md#2-se-borran-todos-los-valores-de-la-pantalla-de-multiparámetro-al-sacar-una-sola-sonda) | Al sacar una sonda del agua se borran las tres lecturas | Corregido |
| [3](errores.md#3-el-valor-de-una-sonda-se-queda-congelado-si-se-suelta-el-agarrador-con-la-sonda-dentro-del-agua) | El valor se queda congelado al soltar el agarrador con la sonda en el agua | Corregido |
| [7](errores.md#7-las-sondas-caen-de-forma-anómala-si-se-presiona-clic-derecho-otra-vez-mientras-se-están-usando) | La sonda cae de forma anómala y queda inaccesible al soltarla con clic derecho | Corregido |
| — | Tipo de sonda escrito como texto libre y formato de números según el idioma del sistema | Corregido (mejora preventiva) |

## Scripts afectados

| Antes | Ahora | Cambio |
|---|---|---|
| `WaterProbe.cs` | `WaterProbe.cs` | Usa `ProbeType`, toma una lectura nueva cada `sampleInterval` segundos mientras está en el agua y borra solo su propia lectura. |
| `MultiparameterScreen.cs` | `MultiparameterScreen.cs` | `ShowReading` / `ClearReading` por tipo de sonda; `ClearAll` solo al iniciar. |
| `WaterZone.cs` | `WaterZone.cs` | Un único método `Sample(ProbeType)` en lugar de tres propiedades. |
| `AgarradorTelescopico.cs` | `TelescopicGrabber.cs` | Ya no lee el ratón; solo acopla y suelta la sonda. |
| `Grab.cs` | `PlayerInteractor.cs` | Único script que lee el ratón; al soltar el agarrador suelta también la sonda. |
| — | `ProbeType.cs` (nuevo) | Enumeración `Ph`, `DissolvedOxygen`, `Conductivity`. |
| — | `Interactable.cs` (nuevo) | Guarda y restaura el estado original de cada objeto (padre, escala, colisionadores y física). |
| — | `ReturnToOrigin.cs` (nuevo) | Devuelve el objeto a su sitio si queda abandonado. |

Los campos renombrados llevan `[FormerlySerializedAs]` (`pantallaMultiparametro` → `screen`, `textoPH` → `phText`, etc.), así que las referencias ya asignadas en la escena y en los prefabs se conservan.

---

## Error 2 — Se borran todos los valores al sacar una sola sonda

### Causa

Al salir del agua, `WaterProbe.OnTriggerExit` llamaba a `MultiparameterScreen.ResetearPantalla()`, que ponía `--` en **los tres** textos sin importar qué sonda había salido:

```csharp
// Antes — WaterProbe.cs
private void OnTriggerExit(Collider other)
{
    if (other.CompareTag("Water"))
        pantallaMultiparametro.ResetearPantalla();   // borra pH, O2 y Cond
}
```

### Corrección

La pantalla ahora tiene un método para borrar una sola lectura, y cada sonda borra únicamente la suya:

```csharp
// Ahora — WaterProbe.cs
private void OnTriggerExit(Collider other)
{
    if (screen == null || !other.TryGetComponent(out WaterZone _)) return;
    screen.ClearReading(probeType);   // solo el valor de esta sonda
}
```

`ClearAll()` se mantiene, pero solo se usa en `Awake()` para dejar la pantalla en `--` al iniciar la escena.

### Verificación

1. Meter las tres sondas en el agua: se muestran los tres valores.
2. Sacar solo la de pH: el pH vuelve a `--` y O2 y Conductividad siguen visibles.

---

## Error 3 — El valor se queda congelado al soltar el agarrador con la sonda en el agua

### Causa

Había dos problemas:

1. **La sonda solo se medía una vez.** `WaterProbe` tomaba una única muestra en `OnTriggerEnter`. Mientras la sonda seguía sumergida no se volvía a medir, así que el número quedaba fijo aunque `WaterZone` añade una variación aleatoria en cada muestra.
2. **La sonda quedaba pegada al agarrador caído.** Al soltar el agarrador (`Grab.SoltarDerecha()`) la sonda **seguía hija de la punta**: escalada ×6, con colisionadores en modo *trigger* y física desactivada. Además, `AgarradorTelescopico.Update()` terminaba en la primera línea si el agarrador no estaba equipado (`if (!estaEquipado) return;`), por lo que el clic derecho ya no podía soltarla.

### Corrección

**Muestreo periódico (`WaterProbe.cs`):**

```csharp
// Ahora — WaterProbe.cs
private void Update()
{
    if (currentZone == null) return;

    RemoveStaleColliders();
    if (currentZone == null) return;

    timeUntilNextSample -= Time.deltaTime;
    if (timeUntilNextSample <= 0f) TakeSample();
}
```

- Al entrar al agua la sonda muestra una lectura al momento y después toma una nueva cada `sampleInterval` segundos (1 s por defecto, configurable en el Inspector).
- Funciona igual si la sonda está en la punta del agarrador o suelta dentro del agua.
- Se usa `Time.deltaTime`, así que mientras el juego está en pausa (`Time.timeScale = 0`, con el formulario o el panel de información abiertos) no se toman lecturas nuevas.
- La sonda guarda en un `HashSet` los colisionadores de agua que está tocando. Un `OnTriggerEnter` repetido no se cuenta dos veces, y la lectura solo se borra cuando sale de **todos** (por ejemplo, si una zona de agua tiene varios colisionadores o dos zonas se solapan).
- Si un colisionador de agua se destruye o se desactiva con la sonda dentro, Unity no envía `OnTriggerExit`. `RemoveStaleColliders()` lo detecta en `Update()` y borra la lectura.
- Al desactivar la sonda (`OnDisable`) se borra su lectura.

**Liberación de la sonda:**

- Al soltar el agarrador, `PlayerInteractor.ReleaseRight()` suelta primero la sonda (`equippedGrabber.ReleaseProbe()`), así que la sonda nunca queda pegada a un agarrador en el suelo.
- `Interactable.Release()` devuelve la sonda a su padre original y restaura su escala, sus colisionadores y su física tal como estaban al iniciar la escena.
- Si la sonda sale del agua al caer, `OnTriggerExit` borra su lectura (error 2); si sigue dentro, la lectura se sigue actualizando.

### Verificación

1. Acoplar una sonda de pH al agarrador y sumergirla: el valor cambia aproximadamente cada segundo (entre 7.40 y 7.60 con los valores por defecto).
2. Soltar el agarrador con clic izquierdo dejando la sonda en el agua: la sonda se suelta y el valor se sigue actualizando.
3. Abrir el formulario con [F]: el valor deja de cambiar mientras el juego está en pausa y vuelve a cambiar al cerrarlo.
4. Sacar la sonda del agua: su valor vuelve a `--`.

---

## Error 7 — La sonda cae de forma anómala y queda inaccesible al soltarla con clic derecho

### Causa

`AgarradorTelescopico.SoltarSonda()` deshacía el acople a mano:

- Ponía **todos** los colisionadores con `isTrigger = false` y `enabled = true`, sin respetar cómo estaban configurados originalmente en el prefab.
- Activaba la gravedad sin limpiar la velocidad, en plena zona de agua (que es un *trigger* y no detiene la caída).
- No había ningún mecanismo para recuperar una sonda que cayera fuera del alcance del jugador.

### Corrección

- `TelescopicGrabber.AttachProbe()` acopla la sonda con `Interactable.Hold(tip, ColliderMode.Trigger, probeScaleAtTip)`; `ReleaseProbe()` la suelta con `Interactable.Release()`.
- `Interactable` guarda el estado original **una sola vez** en `Awake()` (padre, posición, rotación, escala, `isTrigger`/`enabled` de cada colisionador y `isKinematic`/`useGravity` del `Rigidbody`) y siempre restaura esos valores, por lo que repetir el ciclo acoplar/soltar no acumula cambios.
- `FreezePhysics()` pone la velocidad lineal y angular a cero antes de congelar la física.
- Cada sonda tiene ahora el componente `ReturnToOrigin`: cuando queda suelta vuelve sola a su posición original, a los **2 s** si está dentro de la zona de herramientas (`ToolZone`) y a los **30 s** si está fuera. Aunque caiga a un lugar inaccesible, el jugador la recupera.
- La escala en la punta (antes un `6f` fijo aplicado en cada fotograma) es el campo configurable `probeScaleAtTip` del agarrador.

### Verificación

1. Acoplar una sonda, sumergirla y pulsar clic derecho: la sonda se suelta con su tamaño original.
2. Si queda fuera del alcance, a los 30 s vuelve a su sitio inicial.
3. Repetir varias veces acoplar/soltar: la sonda no cambia de tamaño ni de comportamiento.

---

## Mejora preventiva — Tipo de sonda y formato de los valores

### Causa

- El tipo de sonda era un texto libre en el Inspector (`tipoSonda`, *"Escribe exactamente: pH, O2 o Conductividad"*). Un error de escritura o un espacio de más hacía que el `switch` no coincidiera y la sonda no mostrara nada, sin ningún aviso.
- `WaterProbe` dependía de la etiqueta `Water` y la pantalla formateaba los números con el idioma del sistema (en español, `7,50` en lugar de `7.50`).

### Corrección

- `tipoSonda` (texto) pasa a ser `probeType` (enumeración `ProbeType`). En los prefabs quedó: pH = `Ph`, O2 = `DissolvedOxygen`, Conductividad = `Conductivity`.
- La sonda detecta el agua por el componente `WaterZone` (`TryGetComponent`), no por la etiqueta.
- Si a una sonda le falta la referencia a la pantalla, se muestra un aviso en la consola en lugar de fallar en silencio.
- Los valores se formatean con `CultureInfo.InvariantCulture`: siempre `7.50`, `8.20 mg/L`, `300 µS/cm`.

### Observación

Antes, `WaterZone` aplicaba la misma variación (`variationRange = 0.1`) a los tres parámetros. Como la conductividad se muestra sin decimales (`F0`), su valor no variaba en pantalla. Ahora cada parámetro tiene su propio margen (`phVariation`, `dissolvedOxygenVariation` y `conductivityVariation`), con los valores de [valores-referencia-sondas.md](valores-referencia-sondas.md).
