# Minimapa, mapa grande y flecha guía

Minimapa al estilo del mod **JourneyMap** de Minecraft: vista cenital del terreno con el norte arriba, el jugador como una flecha que gira según hacia dónde mira, marcadores de los sitios de muestreo y coordenadas debajo. Con **[G]** se abre un mapa grande con la leyenda de lugares. Una flecha en la parte superior de la pantalla indica a dónde ir en cada paso.

## Scripts

| Script | Función |
|---|---|
| `MinimapController.cs` | Hornea el mapa al iniciar, dibuja el minimapa (esquina inferior derecha) y el mapa grande ([G]). |
| `GuideArrow.cs` | Flecha guía en la parte superior de la pantalla, con el nombre y la distancia del objetivo. |
| `MapMarker.cs` | Marca un objeto en el mapa (nombre y color). Se añade solo a cada `WaterZone` y `ToolZone`. |
| `MapUI.cs` | Funciones compartidas: crea el Canvas, textos, imágenes y los sprites (círculo y flecha) por código. |

No hay que importar imágenes ni crear la interfaz a mano: los scripts la construyen solos al iniciar.

## Cómo funciona

- **Horneado.** Al iniciar el juego, una cámara ortográfica temporal mira el terreno desde arriba y lo dibuja **una sola vez** en una textura (`RenderTexture` de 2048 px). Después se destruye. El minimapa y el mapa grande muestran trozos de esa textura, así que no se renderiza nada extra cada frame (importante en WebGL).
- **Área.** Se calcula con los `Terrain` cargados (el de `DemoScene`). Durante el horneado se quita la niebla y se fuerza el máximo detalle de árboles, para que se vean bien desde arriba.
- **Solo el escenario.** El mapa no muestra objetos: solo el terreno (con árboles y hierba) y lo que está en la misma escena que el `Terrain` (agua, rocas, casas). Mientras se hornea se ocultan el jugador, todo lo de `SampleScene` (herramientas, sondas, botellas, equipos), los objetos de la capa `Object_Interactable` y los animales. Para llegar a cada sitio están los marcadores y la flecha guía.
- **Marcadores.** Cada `WaterZone` (los `Lugar…`) aparece en azul con su nombre limpio (`Lugar1_Lago` → `Lago`), y cada `ToolZone` en naranja como «Herramientas».
- **Flecha guía.** Mientras el jugador se equipa, señala la **caja de herramientas** más cercana. Cuando sostiene el agarrador con una sonda acoplada, señala el **sitio de muestreo** más cercano. Se oculta al llegar (a 4 m). En el minimapa ese objetivo late y, si queda fuera de la vista, se pega al borde en su dirección.
- **Pausa.** Con el formulario o el panel de información abiertos (`timeScale = 0`) el mapa y la flecha se ocultan.

## Controles

| Tecla | Acción |
|---|---|
| **G** | Abrir / cerrar el mapa grande. |
| Rueda del ratón | Acercar / alejar (minimapa o mapa grande, el que esté visible). |
| **+** / **-** (también las del teclado numérico) | Acercar / alejar el minimapa. |

## Configuración en Unity

### 1. Añadir los componentes

1. Espera a que Unity compile los scripts nuevos y comprueba que la **Console** no tiene errores.
2. Abre `Assets/Scenes/SampleScene` (la escena del jugador y de los sitios de muestreo).
3. En la **Hierarchy**: clic derecho → **Create Empty**, y llámalo `Minimapa`. Debe estar en la raíz, no dentro del jugador.
4. Con `Minimapa` seleccionado, en el **Inspector**: **Add Component** → `MinimapController`. La flecha guía (`GuideArrow`) es opcional y el prefab `MiniMap` no la incluye: sin ella no aparece el texto del destino con la distancia en la parte superior de la pantalla.
5. Guarda la escena (**Ctrl + S**).

Eso es todo lo obligatorio. Los valores por defecto ya están pensados para el proyecto.

### 2. Comprobar el jugador

El mapa encuentra al jugador por la etiqueta **Player**. El prefab `Player` ya la tiene. Si alguna vez se cambia, en el objeto raíz del jugador pon **Tag → Player**.

### 3. Probar en el editor

El terreno está en `DemoScene` y el jugador en `SampleScene`; en el juego, el menú carga las dos. Para probar desde el editor hay dos opciones:

- Empezar desde `MenuPrincipal` y pulsar Jugar, **o**
- Con `SampleScene` abierta, arrastrar `DemoScene` desde la ventana **Project** a la **Hierarchy** (quedan las dos abiertas a la vez) y pulsar **Play**.

Si se da Play solo con `SampleScene`, no hay `Terrain`: la Console muestra un aviso y el mapa usa el área manual (**World Center** / **World Size**), casi vacía.

### 4. Ajustes opcionales del Inspector

**`MinimapController`**

| Campo | Para qué sirve |
|---|---|
| Use Terrain Bounds | Activo: el área del mapa es la del terreno. Desactívalo para fijarla a mano con World Center / World Size. |
| Map Layers | Capas del escenario que se dibujan en el mapa. Los objetos (herramientas, sondas, equipos, animales) y las capas `Player` y `UI` nunca se dibujan. |
| Bake Resolution | Calidad del mapa. Si en WebGL hay problemas de memoria, bájalo a 1024. |
| Minimap Size / Screen Margin | Tamaño del minimapa y separación de la esquina (px para 1080 de alto). |
| Minimap Meters (Min / Max) | Metros que se ven en el minimapa y los límites del zoom. |
| Big Map Key | Tecla del mapa grande (G por defecto). |
| Mark Water Zones / Mark Tool Zones | Crear o no los marcadores automáticos, con su color y nombre. |
| Frame Color / Player Color | Colores del marco y de la flecha del jugador. |

**`GuideArrow`**

| Campo | Para qué sirve |
|---|---|
| Arrive Distance | A cuántos metros del objetivo se oculta la flecha. |
| Top Offset | Distancia desde el borde superior; queda debajo del texto del paso actual. |
| Arrow Size / Arrow Color | Tamaño y color de la flecha. |
| Tools Label / Grabber Label | Textos que se muestran como destino. |

### 5. Cambiar el nombre o el color de un lugar (opcional)

Los nombres automáticos salen del nombre del objeto (`Lugar2_Aguas_Resi_Domes` → «Aguas Resi Domes»). Para poner otro:

1. Selecciona el objeto del sitio en la Hierarchy (por ejemplo `Lugar2_Aguas_Resi_Domes`).
2. **Add Component** → `MapMarker`.
3. Escribe el **Label** (p. ej. «Aguas residuales domésticas») y elige el **Color**.
4. Marca **Show Label On Minimap** si quieres que el nombre se vea también en el minimapa.

Si el objeto ya tiene un `MapMarker`, el minimapa no le pone el automático. También sirve para marcar cualquier otro lugar de la escena.

## Verificación

1. Al entrar al juego aparece el minimapa en la esquina inferior derecha, con el terreno, las letras N/S/E/O, la flecha blanca del jugador y las coordenadas debajo.
2. Al girar con el ratón, la flecha del jugador gira; el mapa no (norte siempre arriba).
3. La rueda del ratón acerca y aleja el minimapa.
4. Al acercarse a un sitio de muestreo, debajo de las coordenadas aparece su nombre.
5. **G** abre el mapa grande con todo el terreno y la leyenda de lugares con su distancia; la rueda acerca y aleja; **G** lo cierra.
6. Al empezar, la flecha guía señala la caja de herramientas; con el agarrador y una sonda acoplada, señala el sitio de muestreo más cercano y en el minimapa ese sitio late.
7. Al abrir el formulario ([F]) o el panel de información ([I]), el mapa y la flecha desaparecen y vuelven al cerrarlo.
