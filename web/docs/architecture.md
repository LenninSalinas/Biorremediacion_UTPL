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

## Gestión de sesiones y autorización

### Tecnologías utilizadas

- Node.js 24.
- Express.
- PostgreSQL mediante Supabase.
- Librería `pg`.
- Módulo nativo `node:crypto`.
- Cookies HttpOnly.
- Node.js Test Runner.

No se incorporaron nuevas dependencias para la gestión de sesiones.

### Arquitectura de autenticación

La autenticación se realiza mediante la API institucional UTPL.

Después de validar las credenciales, el backend registra o actualiza
al usuario institucional y genera una sesión de autenticación
persistente en PostgreSQL.

```text
Frontend
    |
    v
Controlador de autenticación
    |
    v
Servicio de autenticación
    |
    +----> API institucional UTPL
    |
    +----> Repositorio de usuarios
    |
    +----> Servicio de sesiones
                  |
                  v
           Repositorio de sesiones
                  |
                  v
           PostgreSQL (Supabase)
```

### Persistencia de sesiones

Se incorporó la migración:

`database/migrations/003_auth_sessions.sql`

La tabla `sesiones_auth` permite almacenar y administrar las sesiones
de autenticación independientemente de las partidas ejecutadas
en el simulador.

Los tokens se generan utilizando números aleatorios criptográficamente
seguros. PostgreSQL almacena exclusivamente su hash SHA-256.

### Política de sesiones

| Característica | Configuración |
|---|---|
| Duración máxima | 8 horas |
| Tiempo máximo de inactividad | 30 minutos |
| Renovación por actividad válida | Habilitada |
| Revocación de sesiones | Habilitada |
| Almacenamiento | PostgreSQL |
| Longitud del token | 32 bytes |
| Algoritmo de hash | SHA-256 |
| Cookie HttpOnly | Habilitada |
| Cookie Secure | Habilitada en producción |
| SameSite | Lax |

### Endpoints de autenticación

| Método | Endpoint | Descripción |
|---|---|---|
| POST | `/api/login-proxy` | Autenticación institucional y creación de sesión |
| GET | `/api/session` | Consulta de la sesión autenticada |
| POST | `/api/logout` | Revocación de la sesión y eliminación de la cookie |

### Middlewares de seguridad

- `auth.middleware.js`: validación de sesiones de autenticación.
- `role.middleware.js`: autorización reutilizable basada en roles.
- `csrf.middleware.js`: protección de las operaciones de inicio y cierre de sesión.
- `rateLimit.middleware.js`: limitación de intentos de autenticación.
- `error.middleware.js`: manejo centralizado de errores.

El middleware de autorización utiliza el rol obtenido por el backend.
No confía en roles proporcionados mediante parámetros, cabeceras
personalizadas o el cuerpo de las peticiones.

La protección CSRF utiliza una cabecera personalizada y comprobaciones
de Fetch Metadata cuando están disponibles. Su funcionamiento requiere
mantener una política restrictiva de CORS.

### Roles institucionales

| Rol | Código | Estado |
|---|---|---|
| Estudiante | `estudiante` | Confirmado |
| Docente | `docente` | Provisional, pendiente de confirmación institucional |

La infraestructura de autorización está preparada para proteger
las futuras rutas funcionales del simulador y del panel docente.

### Servicio API del frontend

Se incorporó el módulo:

`public/js/api/auth.api.mjs`

Este servicio centraliza las peticiones de inicio de sesión,
consulta de sesión y cierre de sesión.

Su integración con las interfaces definitivas se realizará
en una fase posterior.

### Pruebas automatizadas

Para ejecutar las pruebas habituales:

```bash
npm test
```

Para ejecutar todas las pruebas, incluyendo las integraciones reales
con PostgreSQL, desde el entorno Docker de desarrollo:

```bash
docker compose exec -e RUN_DB_TESTS=1 web node --test --test-concurrency=1
```

Resultados de la verificación del 19 de diciembre de 2026:

| Resultado | Cantidad |
|---|---:|
| Pruebas ejecutadas | 115 |
| Pruebas exitosas | 115 |
| Pruebas fallidas | 0 |
| Pruebas omitidas | 0 |

Las pruebas de integración con PostgreSQL utilizan la base de datos
de desarrollo. Las pruebas de autenticación institucional simulan
las respuestas de la API UTPL.

### Limitaciones y trabajo pendiente

- Integrar el nuevo servicio de autenticación con las interfaces web.
- Eliminar el almacenamiento antiguo de identidad y roles en localStorage.
- Confirmar el código institucional del rol docente.
- Aplicar la autorización a las nuevas rutas funcionales.
- Definir la limpieza periódica de sesiones expiradas y revocadas.
- Implementar el almacenamiento de partidas, progreso y rúbricas.
- Implementar las consultas, estadísticas y exportaciones docentes.
- Validar el despliegue en producción.
- Realizar pruebas de carga para 500 usuarios simultáneos.

La implementación constituye la infraestructura de autenticación
y autorización del proyecto, pero no representa todavía una
versión definitiva para producción.
