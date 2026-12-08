const { authenticateUser } = require('../integrations/utpl.client');

/**
 * Gestiona la autenticación institucional.
 * No depende de Express ni de objetos req y res
 */
async function login(username, password) {

    const { ok, status, data } =
        await authenticateUser(username, password);

    // Servicio institucional no disponible.
    if (status >= 500 || status === 429) {
        return {
            success: false,
            reason: 'SERVICE_UNAVAILABLE'
        };
    }

    // Credenciales rechazadas.
    if (!ok || data?.errorMessage) {
        return {
            success: false,
            reason: 'INVALID_CREDENTIALS'
        };
    }

    // Validación de la respuesta institucional.
    if (
        !data ||
        typeof data !== 'object' ||
        Array.isArray(data) ||
        typeof data.firstName !== 'string' ||
        !data.firstName.trim() ||
        typeof data.role?.code !== 'string' ||
        !data.role.code.trim()
    ) {
        return {
            success: false,
            reason: 'INVALID_RESPONSE'
        };
    }

    // Construcción del perfil autorizado para el frontend.
    const user = {
        firstName: data.firstName,

        lastName: typeof data.lastName === 'string'
            ? data.lastName
            : "",

        role: {
            code: data.role.code
        },

        permissions: Array.isArray(data.permissions)
            ? data.permissions
                .filter(p => p && typeof p.code === 'string')
                .map(p => ({ code: p.code }))
            : []
    };

    return {
        success: true,
        user
    };
}

module.exports = {
    login
};
