const { API_URL, AUTH_TOKEN } = require('../config/env');

// Tiempo máximo de espera de la API institucional.
const TIMEOUT_MS = 10000;

/**
 * Realiza una petición de autenticación a la API UTPL
 *
 * @param {string} username
 * @param {string} password
 * @returns {Promise<object>}
 */
async function authenticateUser(username, password) {

    if (!API_URL || !AUTH_TOKEN) {
        throw new Error('UTPL_CONFIG_ERROR');
    }

    const response = await fetch(API_URL, {
        method: 'POST',

        headers: {
            'Content-Type': 'application/json',
            'Accept': 'application/json',
            'Authorization': AUTH_TOKEN
        },

        body: JSON.stringify({
            username,
            password
        }),

        // Evita mantener peticiones pendientes indefinidamente.
        signal: AbortSignal.timeout(TIMEOUT_MS),

        // Evita redirecciones inesperadas con credenciales.
        redirect: 'error'
    });

    const data = await response.json().catch((error) => {
        if (error.name === 'TimeoutError' ||
            error.name === 'AbortError') {
            throw error;
        }

        return null;
    });

    return {
        ok: response.ok,
        status: response.status,
        data
    };
}

module.exports = {
    authenticateUser
};
