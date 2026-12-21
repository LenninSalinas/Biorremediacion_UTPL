const {
    SESSION_MAX_AGE_MS,
    SESSION_IDLE_TIMEOUT_MS
} = require('../config/session');

/**
 * Registra una nueva sesión de autenticación
 *
 * @param {string} tokenHash
 * @param {number} idUsuario
 * @param {object} db
 * @returns {Promise<object>}
 */
async function createSession(
    tokenHash,
    idUsuario,
    db = require('../config/database').pool
) {

    const query = `
        INSERT INTO public.sesiones_auth (
            token_hash,
            id_usuario,
            creada_en,
            ultima_actividad_en,
            expira_en
        )
        VALUES (
            $1,
            $2,
            statement_timestamp(),
            statement_timestamp(),
            statement_timestamp()
                + ($3::integer * INTERVAL '1 millisecond')
        )
        RETURNING
            id_usuario,
            creada_en,
            expira_en
    `;

    const values = [
        tokenHash,
        idUsuario,
        SESSION_MAX_AGE_MS
    ];

    const result = await db.query(query, values);

    return result.rows[0];
}

/**
 * Verifica una sesión y actualiza su última actividad
 *
 * Devuelve null si no existe, expiró o fue revocada
 *
 * @param {string} tokenHash
 * @param {object} db
 * @returns {Promise<object|null>}
 */
async function validateAndTouchSession(
    tokenHash,
    db = require('../config/database').pool
) {

    const query = `
        UPDATE public.sesiones_auth AS s

        SET ultima_actividad_en = GREATEST(
            s.ultima_actividad_en,
            statement_timestamp()
        )

        FROM public.usuarios AS u

        WHERE s.token_hash = $1

            AND s.id_usuario = u.id_usuario

            AND s.revocada_en IS NULL

            AND s.expira_en > statement_timestamp()

            AND s.ultima_actividad_en >
                statement_timestamp()
                - ($2::integer * INTERVAL '1 millisecond')

        RETURNING
            s.id_usuario,
            u.username,
            u.nombres,
            u.apellidos,
            u.rol,
            s.ultima_actividad_en,
            s.expira_en
    `;

    const values = [
        tokenHash,
        SESSION_IDLE_TIMEOUT_MS
    ];

    const result = await db.query(query, values);

    return result.rows[0] || null;
}

/**
 * Revoca una sesión de autenticación
 *
 * @param {string} tokenHash
 * @param {object} db
 * @returns {Promise<boolean>}
 */
async function revokeSession(
    tokenHash,
    db = require('../config/database').pool
) {

    const query = `
        UPDATE public.sesiones_auth

        SET revocada_en = GREATEST(
            creada_en,
            statement_timestamp()
        )

        WHERE token_hash = $1
            AND revocada_en IS NULL

        RETURNING id_usuario
    `;

    const result = await db.query(
        query,
        [tokenHash]
    );

    return result.rowCount > 0;
}

module.exports = {
    createSession,
    validateAndTouchSession,
    revokeSession
};
