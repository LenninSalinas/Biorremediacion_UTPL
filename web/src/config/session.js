/**
 * Configuración centralizada de sesiones
 */

const SESSION_COOKIE_NAME = 'biorremediacion_session';

const SESSION_MAX_AGE_MS = 8 * 60 * 60 * 1000;

const SESSION_IDLE_TIMEOUT_MS = 30 * 60 * 1000;

const SESSION_TOKEN_BYTES = 32;

/**
 * Configuración de seguridad de la cookie
 */
function getSessionCookieOptions(nodeEnv) {

    const isLocalEnvironment =
        nodeEnv === 'development' ||
        nodeEnv === 'test';

    const isVercel = process.env.VERCEL === '1';

    return {
        httpOnly: true,
        secure: isVercel || !isLocalEnvironment,
        sameSite: 'lax',
        path: '/'
    };
}

module.exports = Object.freeze({
    SESSION_COOKIE_NAME,
    SESSION_MAX_AGE_MS,
    SESSION_IDLE_TIMEOUT_MS,
    SESSION_TOKEN_BYTES,
    getSessionCookieOptions
});
