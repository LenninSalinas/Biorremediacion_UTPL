const {
    generateSessionToken,
    isValidSessionToken,
    hashSessionToken
} = require('../utils/token');

const sesionesRepository = require(
    '../repositories/sesiones.repository'
);

/**
 * Crea una sesión de autenticación
 *
 * Devuelve el token original exclusivamente
 * para que el controlador lo entregue mediante una cookie
 *
 * @param {number} idUsuario
 * @returns {Promise<object>}
 */
async function createAuthSession(idUsuario) {

    // Validar el identificador PostgreSQL
    if (
        !Number.isInteger(idUsuario) ||
        idUsuario <= 0 ||
        idUsuario > 2147483647
    ) {
        throw new TypeError('INVALID_SESSION_USER');
    }

    // Generar el token original
    const token = generateSessionToken();

    // Calcular su hash
    const tokenHash = hashSessionToken(token);

    // Almacenar exclusivamente el hash en PostgreSQL
    const session = await sesionesRepository.createSession(
        tokenHash,
        idUsuario
    );

    // Verificar la respuesta del repositorio
    if (
        !session ||
        session.id_usuario !== idUsuario ||
        !(session.expira_en instanceof Date) ||
        !Number.isFinite(session.expira_en.getTime())
    ) {
        throw new Error('INVALID_SESSION_RECORD');
    }

    return {
        token,
        expiresAt: session.expira_en
    };
}

/**
 * Valida una sesión existente
 *
 * @param {string} token
 * @returns {Promise<object|null>}
 */
async function validateAuthSession(token) {

    // Rechazar tokens inválidos sin consultar PostgreSQL
    if (!isValidSessionToken(token)) {
        return null;
    }

    const tokenHash = hashSessionToken(token);

    return sesionesRepository.validateAndTouchSession(
        tokenHash
    );
}

/**
 * Revoca una sesión de autenticación
 *
 * @param {string} token
 * @returns {Promise<boolean>}
 */
async function revokeAuthSession(token) {

    if (!isValidSessionToken(token)) {
        return false;
    }

    const tokenHash = hashSessionToken(token);

    return sesionesRepository.revokeSession(
        tokenHash
    );
}

module.exports = {
    createAuthSession,
    validateAuthSession,
    revokeAuthSession
};
