# Documentación — Biorremediación UTPL

Esta carpeta reúne la documentación técnica del proyecto.

## Estructura del repositorio

| Carpeta | Contenido |
|---|---|
| `simulador/` | Proyecto de Unity 6 (`simulador/Biorremediacion_UTPL`). |
| `web/` | Página de inicio de sesión (Express) desplegada en Vercel. El frontend está en `web/public/` y el servidor en `web/server.js`. |
| `documentacion/` | Documentación técnica, manuales y decisiones del proyecto. |

## Documentos

- [Limpieza del proyecto](limpieza-proyecto.md): elementos eliminados (escenas, scripts, paquetes y versiones compiladas) y cómo se comprobó que no se usaban.
- [Publicación en itch.io](publicacion-itchio.md): cómo generar la build web, empaquetarla y publicarla en la página institucional.
- [Prueba de clonado desde cero](prueba-clonado.md): registro de la descarga, apertura y compilación del proyecto en un equipo limpio.
- [Errores identificados](errores.md): registro de los errores encontrados en la versión WebGL.
- [Correcciones de las sondas](correcciones-sondas.md): causa y corrección de los errores de las sondas (pH, O2 y Conductividad).
- [Secuencia de agarre y subida a la caja](secuencia-y-subir-caja.md): pasos obligatorios antes de agarrar las herramientas, cómo sube el jugador a la caja de herramientas y cómo vuelven las herramientas a su sitio.
- [Minimapa, mapa grande y flecha guía](minimapa.md): cómo funciona el minimapa estilo JourneyMap, el mapa grande con [G], la flecha guía y cómo configurarlos en Unity.
- [Estados del simulador](estados-del-simulador.md): diagrama de estados (exploración, panel, ficha, resumen y pausa), qué pasa con el tiempo y el cursor en cada uno, qué hace Esc y el menú de pausa.
- [Hielera, etiquetas y entrega en el laboratorio](guia-hielera-y-muestras.md): guía paso a paso para montar la hielera en Unity, probarla y subirla en una rama aparte.
- [Campos de la ficha de registro](campos-ficha.md): qué campos tiene la ficha, quién llena cada uno, qué valores son válidos y en qué formato se envían a la web.

## Requisitos para trabajar en el proyecto

- **Git LFS** instalado en cada equipo (`git lfs install`, una sola vez). Sin él, los modelos, texturas, audio, terrenos e iluminación se descargan como punteros y Unity no puede leerlos.
- **Clonar en una ruta corta** (por ejemplo `C:\proyectos`): algunas rutas del proyecto tienen 160 caracteres y Windows no admite más de 260 si no están activadas las rutas largas. Alternativa: `git config --global core.longpaths true`.
- **Unity 6** (6000.0.38f1).
- **Node.js** para ejecutar la web en local (`npm install` dentro de `web/`).

## Variables de entorno de la web

La web necesita estas variables. En local van en `web/.env` (ignorado por Git; ver `web/.env.example`) y en producción en *Vercel → Settings → Environment Variables*:

| Variable | Descripción |
|---|---|
| `API_URL` | URL del servicio de autenticación. |
| `AUTH_TOKEN` | Token de autorización del servicio. **Nunca** se escribe en el código. |

## Despliegue de la web en Vercel

| Ajuste del proyecto en Vercel | Valor |
|---|---|
| Root Directory | `web` |
| Framework Preset | Express |
| Rama de producción | `main` (cada rama y cada PR genera una versión de prueba *Preview*) |

Vercel ejecuta `server.js` como una función y sirve los archivos de `public/` desde su CDN. Por eso todo el frontend (HTML, CSS, JS e imágenes) **tiene que estar dentro de `public/`**: con Express, Vercel ignora `express.static()`. Las cabeceras de seguridad de los archivos estáticos se definen en `web/vercel.json`.

Para probar en local: `npm install` y `node server.js` dentro de `web/`, y abrir `http://localhost:3000`.

## Flujo de trabajo

- La rama `main` está protegida: todo cambio entra por *pull request* con al menos una aprobación.
- No se suben versiones compiladas del simulador al repositorio; la build web se publica en itch.io.
