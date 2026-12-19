const {
    API_URL,
    AUTH_TOKEN,
    NODE_ENV
} = require('../config/env');

const {
    SESSION_COOKIE_NAME,
    getSessionCookieOptions
} = require('../config/session');
const { validateLogin } = require('../validators/auth.validator');
const { login } = require('../services/auth.service');

/**
 * Controlador de autenticación institucional
 * Gestiona las peticiones y respuestas HTTP del login
 */
async function loginController(req, res) {

    // Validar los datos recibidos.
    if (!validateLogin(req.body)) {
        return res.status(400).json({
            errorMessage: "Datos de inicio de sesión inválidos."
        });
    }

    const { username, password } = req.body;

    // Verificar la configuración institucional.
    if (!API_URL || !AUTH_TOKEN) {
        console.error(
            "Faltan las variables de entorno API_URL o AUTH_TOKEN."
        );

        return res.status(500).json({
            errorMessage: "Error de configuración del servidor."
        });
    }

    try {
        // Delegar la autenticación al servicio.
        const result = await login(username, password);

        if (!result.success) {

            switch (result.reason) {

                case 'SERVICE_UNAVAILABLE':
                    return res.status(503).json({
                        errorMessage: "Servicio de autenticación no disponible."
                    });

                case 'INVALID_CREDENTIALS':
                    return res.status(401).json({
                        errorMessage: "Correo o contraseña incorrectos."
                    });

                case 'INVALID_RESPONSE':
                    return res.status(502).json({
                        errorMessage: "Respuesta inválida del servicio institucional."
                    });

                case 'INACTIVE_ACCOUNT':
                    return res.status(403).json({
                        errorMessage: "La cuenta institucional no está activa."
                    });

                case 'USER_IDENTITY_CONFLICT':
                    return res.status(409).json({
                        errorMessage: "No se pudo verificar la identidad del usuario."
                    });

                case 'DATABASE_ERROR':
                    return res.status(503).json({
                        errorMessage: "El servicio de registro no está disponible temporalmente."
                    });

                case 'SESSION_ERROR':
                    return res.status(503).json({
                        errorMessage: "No se pudo iniciar la sesión."
                    });

                default:
                    return res.status(500).json({
                        errorMessage: "Error interno del servidor."
                    });
            }
        }

        // Evitar almacenar información del login en caché
        res.setHeader('Cache-Control', 'no-store');

        // Entregar el token original mediante una cookie
        res.cookie(
            SESSION_COOKIE_NAME,
            result.session.token,
            {
                ...getSessionCookieOptions(NODE_ENV),
                expires: result.session.expiresAt
            }
        );

        // Devolver únicamente el perfil público.
        return res.status(200).json(result.user);

    } catch (error) {

        if (
            error.name === 'TimeoutError' ||
            error.name === 'AbortError'
        ) {
            return res.status(504).json({
                errorMessage: "El servicio de autenticación tardó demasiado en responder."
            });
        }

        console.error(
            "Error en la comunicación con la API UTPL:",
            error.name
        );

        return res.status(502).json({
            errorMessage: "Error de conexión interna."
        });
    }
}

module.exports = {
    loginController
};
