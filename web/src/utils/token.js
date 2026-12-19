const {
    randomBytes,
    createHash
} = require('node:crypto');

const {
    SESSION_TOKEN_BYTES
} = require('../config/session');

/**
 * Genera un token aleatorio para una sesión de autenticación
 *
 * @returns {string}
 */
function generateSessionToken() {

    return randomBytes(SESSION_TOKEN_BYTES)
        .toString('hex');
}

/**
 * Verifica el formato de un token de sesión
 *
 * @param {string} token
 * @returns {boolean}
 */
function isValidSessionToken(token) {

    return (
        typeof token === 'string' &&
        token.length === SESSION_TOKEN_BYTES * 2 &&
        /^[0-9a-f]+$/.test(token)
    );
}

/**
 * Genera el hash SHA-256 de un token de sesión
 *
 * El token original no debe almacenarse en PostgreSQL
 *
 * @param {string} token
 * @returns {string}
 */
function hashSessionToken(token) {

    if (!isValidSessionToken(token)) {

        throw new TypeError('INVALID_SESSION_TOKEN');
    }

    return createHash('sha256')
        .update(token, 'utf8')
        .digest('hex');
}

module.exports = {
    generateSessionToken,
    isValidSessionToken,
    hashSessionToken
};
