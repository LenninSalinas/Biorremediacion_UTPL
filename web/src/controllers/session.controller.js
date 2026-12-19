const { NODE_ENV } = require('../config/env');

const {
    SESSION_COOKIE_NAME,
    getSessionCookieOptions
} = require('../config/session');

const {
    getSessionToken
} = require('../utils/cookies');

const sesionesService = require('../services/sesiones.service');

/**
 * Devuelve el perfil de la sesion autenticada
 *
 * Debe ejecutarse despues del middleware requireAuth
 */
function getSessionController(req, res) {

    if (!req.auth) {

        return res.status(401).json({
            errorMessage: 'Sesion no valida o expirada.'
        });
    }

    res.setHeader('Cache-Control', 'no-store');

    return res.status(200).json({

        firstName: req.auth.firstName,

        lastName: req.auth.lastName,

        role: {
            code: req.auth.role
        },

        expiresAt: req.auth.expiresAt
    });
}

/**
 * Revoca la sesion de autenticacion y elimina
 * la cookie correspondiente del navegador
 */
async function logoutController(req, res) {

    res.setHeader('Cache-Control', 'no-store');

    const token = getSessionToken(req.headers.cookie);

    try {

        // Revocar la sesion si existe un token valido
        if (token) {

            await sesionesService.revokeAuthSession(token);
        }

        // Eliminar la cookie del navegador
        res.clearCookie(
            SESSION_COOKIE_NAME,
            getSessionCookieOptions(NODE_ENV)
        );

        return res.status(204).end();

    } catch (error) {

        console.error(
            'Error durante la revocacion de la sesion.'
        );

        return res.status(503).json({
            errorMessage: 'No fue posible cerrar la sesion. Intente nuevamente.'
        });
    }
}

module.exports = {
    getSessionController,
    logoutController
};
