const { authenticateUser } = require('../integrations/utpl.client');

const {
    validateInstitutionalUser
} = require('../validators/usuario.validator');

const usuariosRepository = require('../repositories/usuarios.repository');

const sesionesService = require('./sesiones.service');

/**
 * Gestiona la autenticación y persistencia institucional
 * No depende de Express ni de objetos req y res
 */
async function login(username, password) {

    const { ok, status, data } =
        await authenticateUser(username, password);

    // Servicio institucional no disponible
    if (status >= 500 || status === 429) {
        return {
            success: false,
            reason: 'SERVICE_UNAVAILABLE'
        };
    }

    // Credenciales rechazadas
    if (!ok || data?.errorMessage) {
        return {
            success: false,
            reason: 'INVALID_CREDENTIALS'
        };
    }

    // Verificar la estructura de la respuesta institucional
    if (
        !data ||
        typeof data !== 'object' ||
        Array.isArray(data) ||
        typeof data.active !== 'boolean'
    ) {
        return {
            success: false,
            reason: 'INVALID_RESPONSE'
        };
    }

    // Rechazar cuentas institucionales inactivas
    if (!data.active) {
        return {
            success: false,
            reason: 'INACTIVE_ACCOUNT'
        };
    }

    let usuarioInstitucional;

    // Validar y transformar los datos al modelo PostgreSQL
    try {

        usuarioInstitucional = validateInstitutionalUser(data);

    } catch {

        return {
            success: false,
            reason: 'INVALID_RESPONSE'
        };
    }

    // Registrar o actualizar al usuario institucional
    let usuarioPersistido;

    try {

        usuarioPersistido =
            await usuariosRepository.upsertUsuario(
                usuarioInstitucional
            );

    } catch (error) {

        if (error.code === 'USER_IDENTITY_CONFLICT') {

            return {
                success: false,
                reason: 'USER_IDENTITY_CONFLICT'
            };
        }

        // No registrar detalles que puedan contener datos personales
        console.error(
            'Error durante la persistencia del usuario institucional.'
        );

        return {
            success: false,
            reason: 'DATABASE_ERROR'
        };
    }

    let session;

    try {
        session = await sesionesService.createAuthSession(
            usuarioPersistido.id_usuario
        );
    } catch {
        console.error(
            'Error durante la creacion de la sesion de autenticacion.'
        );
        return {
            success: false,
            reason: 'SESSION_ERROR'
        };
    }

    // Construir exclusivamente el perfil necesario para el frontend
    const user = {

        firstName: usuarioInstitucional.nombres,

        lastName: usuarioInstitucional.apellidos || '',

        role: {
            code: usuarioInstitucional.rol
        },

        permissions: Array.isArray(data.permissions)
            ? data.permissions
                .filter(p => p && typeof p.code === 'string')
                .map(p => ({ code: p.code }))
            : []
    };

    return {
        success: true,
        user,
        session
    };
}

module.exports = {
    login
};
