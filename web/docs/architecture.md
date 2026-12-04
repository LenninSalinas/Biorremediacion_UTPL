# Arquitectura web — Biorremediación UTPL

## 1. Arquitectura del sistema

La aplicación web utiliza una arquitectura de monolito modular por capas, implementada mediante Node.js y Express.

Esta arquitectura permite separar responsabilidades, facilitar el mantenimiento, realizar pruebas independientes y ampliar las funcionalidades del sistema sin introducir la complejidad de los microservicios.

## 2. Tecnologías

| Tecnología | Propósito |
|---|---|
| Node.js 24 | Entorno de ejecución del backend |
| Express 5 | Servidor HTTP y API REST |
| HTML, CSS y JavaScript | Desarrollo del frontend |
| Docker | Contenerización de la aplicación |
| Docker Compose | Gestión del entorno de desarrollo |
| dotenv | Gestión de variables de entorno |
| node:test | Pruebas automatizadas |

## 3. Organización del backend

| Directorio | Responsabilidad |
|---|---|
| config/ | Configuración y variables de entorno |
| controllers/ | Gestión de peticiones y respuestas HTTP |
| integrations/ | Comunicación con servicios externos |
| middlewares/ | Seguridad, control de peticiones y errores |
| repositories/ | Acceso a la base de datos (previsto) |
| routes/ | Definición y organización de endpoints |
| services/ | Lógica de negocio |
| utils/ | Funciones auxiliares |
| validators/ | Validación de datos de entrada |

El archivo `src/app.js` configura la aplicación Express, mientras que `server.js` se encarga de iniciar el servidor.

## 4. Seguridad implementada

- Gestión de credenciales mediante variables de entorno.
- Comunicación con la API institucional exclusivamente desde el backend.
- Publicación exclusiva del directorio public/.
- Validación de datos del lado del servidor.
- Cabeceras de seguridad HTTP.
- Limitación de peticiones de autenticación por IP.
- Manejo centralizado de errores.
- Tiempo máximo de espera de 10 segundos para la API institucional.
- Ejecución del contenedor mediante un usuario sin privilegios root.

## 5. Entorno de desarrollo

Para iniciar la aplicación, ejecutar desde el directorio web/:

`docker compose -f compose.yaml -f compose.dev.yaml up -d --build`

La aplicación estará disponible en:

`http://localhost:3000`

Para consultar los registros del servidor:

`docker compose logs -f web`

Para detener el entorno:

`docker compose -f compose.yaml -f compose.dev.yaml down`

## 6. Pruebas automatizadas

El proyecto utiliza el módulo nativo node:test para comprobar el funcionamiento del backend.

- 8 pruebas unitarias.
- 9 pruebas de integración.
- 4 pruebas de seguridad.

Para ejecutar todas las pruebas:

`docker compose exec web node --test`

Las pruebas de integración utilizan respuestas simuladas de la API institucional y no requieren credenciales reales.

## 7. Variables de entorno

La aplicación requiere las siguientes variables:

- API_URL: dirección de la API institucional.
- AUTH_TOKEN: credencial de autorización institucional.
- PORT: puerto de ejecución.
- NODE_ENV: entorno de ejecución.

Las credenciales reales no deben almacenarse en el repositorio Git ni incluirse en la imagen Docker.

## 8. Funcionalidades previstas

- Persistencia mediante PostgreSQL y Supabase.
- Registro automático de usuarios institucionales.
- Gestión de sesiones y autorización por roles.
- Almacenamiento del progreso del simulador.
- Persistencia de rúbricas mediante JSONB.
- Panel de administración docente.
- Integración con Unity WebGL y Cloudflare R2.
- Pruebas de carga para un objetivo de 500 usuarios simultáneos.

## 9. Limitaciones actuales

El limitador de peticiones utiliza almacenamiento en memoria y deberá adaptarse antes de ejecutar múltiples instancias en producción.

La configuración de proxies, las sesiones de autenticación, la autorización por roles y las políticas de seguridad de producción requieren verificaciones adicionales.

Las pruebas realizadas no representan una auditoría integral de seguridad ni garantizan todavía la capacidad de soportar 500 usuarios concurrentes.