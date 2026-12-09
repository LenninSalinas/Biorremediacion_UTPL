# Secuencia obligatoria de agarre y subida a la caja de herramientas

> Simulador de Biorremediación — Versión WebGL
> Cambios pedidos en la revisión: el jugador debe poder subirse a la caja donde están las herramientas sin meterse dentro de su collider, y debe seguir unos pasos en orden antes de agarrar los objetos.

## 1. Subir a la caja de herramientas

### Problema

- La parte de arriba de la caja de herramientas (`Cube (1)` en `SampleScene`) queda a unos **2 m** sobre el suelo, y el salto del jugador (`jump = 5`) solo lo eleva unos **1,3 m**. Saltando no se llega arriba.
- `Movement.OnCollisionStay` marcaba al jugador como "en el suelo" al tocar **cualquier** superficie, también el lateral de la caja. Así, pegado a la caja y saltando varias veces, el jugador "escalaba" la pared y en ese proceso se **metía dentro del collider** de la caja.
- Al chocar en el aire contra la caja, la fricción lo dejaba pegado a la pared y cortaba el salto.

### Corrección (`Movement.cs`)

- **Trepar con [Espacio]:** si delante del jugador hay una superficie plana entre 0,5 m y 3 m por encima de sus pies y hay sitio libre para estar de pie, al pulsar [Espacio] el jugador sube y se coloca encima. El movimiento es primero hacia arriba y luego hacia delante, así nunca atraviesa el borde de la caja. Si no hay nada que trepar, [Espacio] salta como antes.
  - Antes de subir se comprueba que el espacio de destino está libre (`Physics.OverlapCapsule`). Si en ese punto hay una herramienta, se prueba un poco más adelante; si no cabe, no sube.
  - Las herramientas que se pueden agarrar no cuentan como superficie para subirse encima.
  - Se configura en el Inspector del jugador, sección *Climbing*: `maxClimbHeight` (3 m), `minClimbHeight` (0,5 m), `climbDuration` (0,4 s) y `climbableLayers` (capas a las que se puede subir).
- **Salto solo desde el suelo:** solo cuenta como suelo un contacto cuya normal apunte hacia arriba (`normal.y >= 0.7`). Tocar una pared o el lateral de la caja ya no permite saltar otra vez.
- **Fricción según el estado:** el collider del jugador usa dos materiales de física creados al iniciar:
  - *sin fricción* mientras camina o está en el aire, así se desliza por las paredes en lugar de quedarse pegado;
  - *con fricción* (1, combinación `Maximum`) cuando está quieto en el suelo. Sin esto, en las pendientes del terreno el jugador se deslizaba cuesta abajo aunque no se pulsara ninguna tecla.
- **Detección continua de colisiones** en el `Rigidbody` del jugador, para que no se hunda en los colliders al chocar con ellos.
- Mientras el juego está en pausa (formulario o panel de información abiertos) [Espacio] no hace nada.

### Verificación

1. Acercarse a la caja de herramientas mirándola y pulsar [Espacio]: el jugador sube y queda de pie encima.
2. Pegarse a la caja y pulsar [Espacio] varias veces seguidas en el aire: no "escala" la pared ni se mete dentro.
3. En terreno abierto, [Espacio] salta igual que antes.
4. Quedarse quieto en una pendiente: el jugador no se desliza.

---

## 2. Secuencia obligatoria antes de agarrar

### Antes

Solo había que ponerse los dos guantes; después se podía agarrar cualquier herramienta en cualquier orden.

### Ahora

Los objetos solo se resaltan y se pueden agarrar si corresponden al paso actual. En la parte superior de la pantalla se muestra la instrucción del paso:

| Paso | Instrucción en pantalla | Qué se puede agarrar |
|---|---|---|
| 1 | Ponte los dos guantes (clic izquierdo sobre cada guante) | Solo los guantes |
| 2 | Toma el multiparámetro (clic izquierdo) | Multiparámetro (también GPS y botellas, ver nota) |
| 3 | Toma el agarrador telescópico (clic izquierdo) | Solo el agarrador |
| 4 | Apunta a una sonda y acóplala al agarrador (clic derecho) | Solo las sondas |
| 5 | Sumerge la sonda en el agua para medir | Nada más |

- El paso se calcula a partir de lo que el jugador tiene en las manos. Si suelta una herramienta vuelve al paso que corresponde (por ejemplo, si suelta el multiparámetro vuelve al paso 2 y no puede agarrar otra sonda hasta tomarlo de nuevo).
- Si en el paso 2 tiene otro objeto en la mano izquierda, la instrucción le pide que lo suelte primero.
- **Nota:** el GPS y las botellas no forman parte del procedimiento de medición. Se pueden agarrar una vez puestos los guantes, mientras no se haya tomado el multiparámetro (se siguen aplicando las reglas de manos de `GrabRules`).

### Scripts

| Script | Cambio |
|---|---|
| `GrabSequence.cs` (nuevo) | Reglas puras del orden de los pasos: `GetCurrentStep`, `Allows` y `GetInstruction`. |
| `PlayerInteractor.cs` | `IsInteractable` consulta `GrabSequence.Allows` antes de resaltar un objeto; `UpdateStepInstruction` muestra el paso actual. |
| `HUDController.cs` | Nuevo método `ShowStep`. Campo opcional `stepText`: si no se asigna, el texto se crea automáticamente arriba al centro de la pantalla. |

### Verificación

1. Al iniciar, sin guantes, solo se resaltan los guantes y arriba se lee el paso 1.
2. Con los guantes puestos, el agarrador y las sondas no se resaltan hasta tomar el multiparámetro.
3. Con el multiparámetro, solo se resalta el agarrador; con el agarrador, solo las sondas.
4. Al acoplar una sonda aparece el paso 5. Al soltar la sonda (clic derecho) se vuelve al paso 4.

## 3. Retorno de las herramientas a la caja (`ToolZone`)

Cuando una herramienta se suelta **o el jugador la empuja**, `ReturnToOrigin` la devuelve a su sitio original: a los **2 s** si quedó dentro de la zona de herramientas y a los **30 s** si quedó fuera.

### Zona de herramientas

En `SampleScene` hay un objeto `ToolsZone` (prefab `Prefabs Available/ToolsZone.prefab`) con `BoxCollider` + `ToolZone`. Cubre la superficie de la caja `Cube (1)` y el espacio de encima, donde están las herramientas. Es un objeto **aparte** de la caja: `ToolZone` convierte su collider en *trigger*, y si se pusiera en la caja, el jugador y las herramientas la atravesarían. Si el campo **Zone** de `ReturnToOrigin` está vacío, la herramienta comprueba todas las `ToolZone` de la escena (`FindObjectsByType<ToolZone>()`).

### Errores corregidos

| Objeto | Problema | Corrección |
|---|---|---|
| Botellas (`Contenedor_botella 1`, `Contenedor_botella (1) 1`, `Contenedor_botella_vidrio 1`) | Sus prefabs no tenían el componente `ReturnToOrigin`, así que nunca volvían a su sitio. | Se añadió `ReturnToOrigin` a los tres prefabs, con los mismos valores que el resto (2 s / 30 s / 0,5 s). |
| Multiparámetro (y, al límite, las sondas) | La zona se comprobaba con el **pivote** del objeto (`transform.position`). El pivote del multiparámetro está unos 30 cm por debajo del modelo: apoyado en la caja, el pivote quedaba bajo la superficie y fuera de la zona, y esperaba 30 s en vez de 2 s. El de las sondas queda a ~2 cm del borde de la zona. | `ReturnToOrigin` ahora comprueba el **centro visible** del objeto (el centro de los `Renderer` del modelo), que siempre queda dentro de la zona cuando el objeto está sobre la caja. |
| Todas las herramientas | Solo volvían al **soltarlas**. Como tienen `Rigidbody` dinámico, el jugador podía empujarlas (o tirarlas de la caja) caminando contra ellas, y se quedaban donde cayeran para siempre. | `ReturnToOrigin` guarda la posición de **reposo** del objeto (cuando lleva 0,5 s quieto) y, si se aleja más de 5 cm o gira más de 15° sin que nadie lo sostenga, inicia la misma cuenta atrás que al soltarlo (2 s / 30 s). |
| Todas las herramientas | La animación de regreso movía el objeto con sus colliders sólidos: al cruzar la caja tiraba a las herramientas vecinas y podía golpear al jugador. | Durante el regreso los colliders pasan a *trigger* (`Interactable.PrepareForReturn`) y se restauran al llegar. |
| Todas las herramientas | Si el objeto rodaba por el borde de la zona, cada entrada/salida reiniciaba la cuenta atrás y podía no volver nunca. | Se conserva el tiempo ya esperado; solo cambia el límite (2 s o 30 s) según la zona en la que esté en ese momento. |

### Verificación

1. Agarrar una botella y soltarla sobre la caja: vuelve a su sitio a los 2 s.
2. Lo mismo con el multiparámetro.
3. Soltar cualquiera de ellos lejos de la caja: vuelve a los 30 s.
4. Caminar contra una herramienta que está en la caja hasta moverla o tirarla: vuelve sola a su sitio (2 s si sigue sobre la caja, 30 s si cayó fuera).
5. Con varias herramientas juntas, la que regresa atraviesa a las demás sin moverlas.

### Limitación

Con el campo **Zone** vacío, una herramienta vuelve en 2 s si queda dentro de **cualquier** `ToolZone`, aunque sea la de otra caja (`Cube (2)`, `Cube (3)`, `Cube (4)`). Si se quiere que solo cuente la zona de su propia caja, hay que asignársela a mano en el campo **Zone** de `ReturnToOrigin`.

El empuje se detecta por desplazamiento (5 cm / 15°): un roce que mueva la herramienta menos que eso no la hace volver. Ambos valores se ajustan en el Inspector (`Push Distance`, `Push Angle`).
