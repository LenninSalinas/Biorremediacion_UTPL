const {
    getSessionToken
} = require('../utils/cookies');

const sesionesService = require(
    '../services/sesiones.service'
);

/**
 * Verifica la sesión de autenticación del usuario
 *
 * Si es válida, incorpora el perfil autenticado
 * en req.auth para los siguientes componentes
 */
async function requireAuth(req, res, next) {

    // Evitar almacenar respuestas protegidas en caché
    res.setHeader('Cache-Control', 'no-store');

    // Obtener el token exclusivamente desde la cookie
    const token = getSessionToken(
        req.headers.cookie
    );

    if (!token) {

        return res.status(401).json({
            errorMessage: 'Sesion no valida o expirada.'
        });
    }

    let session;

    try {

        // Verificar la sesión y actualizar su actividad
        session = await sesionesService.validateAuthSession(
            token
        );

    } catch {

        // No registrar cookies, tokens ni información personal
        console.error(
            'Error durante la validacion de la sesion.'
        );

        return res.status(503).json({
            errorMessage:
                'Servicio de autenticacion no disponible.'
        });
    }

    // Rechazar sesiones inexistentes, expiradas o revocadas
    if (!session) {

        return res.status(401).json({
            errorMessage: 'Sesion no valida o expirada.'
        });
    }

    // Incorporar el perfil autenticado a la petición
    req.auth = {

        idUsuario: session.id_usuario,

        username: session.username,

        firstName: session.nombres,

        lastName: session.apellidos || '',

        role: session.rol,

        expiresAt: session.expira_en
    };

    // Continuar hacia el siguiente componente
    return next();
}

module.exports = {
    requireAuth
};
