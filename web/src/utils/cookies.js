const {
    SESSION_COOKIE_NAME
} = require('../config/session');

const {
    isValidSessionToken
} = require('./token');

/**
 * Extrae el token de autenticación de la cabecera Cookie
 *
 * Rechaza tokens inválidos y cookies de sesión duplicadas
 *
 * @param {string} cookieHeader
 * @returns {string|null}
 */
function getSessionToken(cookieHeader) {

    if (
        typeof cookieHeader !== 'string' ||
        /[\r\n]/.test(cookieHeader)
    ) {
        return null;
    }

    const cookies = cookieHeader.split(';');

    let token = null;
    let found = false;

    for (const cookie of cookies) {

        const part = cookie.trim();

        const separator = part.indexOf('=');

        if (separator === -1) {

            if (part === SESSION_COOKIE_NAME) {
                return null;
            }

            continue;
        }

        const name = part
            .slice(0, separator)
            .trim();

        if (name !== SESSION_COOKIE_NAME) {
            continue;
        }

        // Rechazar cookies duplicadas
        if (found) {
            return null;
        }

        found = true;

        token = part.slice(separator + 1);
    }

    return isValidSessionToken(token)
        ? token
        : null;
}

module.exports = {
    getSessionToken
};
