/**
 * Acceso a la tabla sesiones_simulador
 *
 * La hora siempre la define PostgreSQL. El estado se guarda en
 * actividad_realizada: en_curso, terminada o interrumpida
 */

/**
 * Registra el inicio de una partida
 *
 * @param {number} idUsuario
 * @param {object} db
 * @returns {Promise<object>}
 */
async function createPartida(
    idUsuario,
    db = require('../config/database').pool
) {

    const query = `
        INSERT INTO public.sesiones_simulador (
            id_usuario,
            hora_inicio,
            actividad_realizada
        )
        VALUES (
            $1,
            statement_timestamp(),
            '{"estado": "en_curso"}'::jsonb
        )
        RETURNING
            id_sesion,
            hora_inicio,
            hora_fin
    `;

    const result = await db.query(query, [idUsuario]);

    return result.rows[0];
}

/**
 * Actualiza la hora de fin provisional de una partida en curso
 *
 * Devuelve null si no existe, es de otro usuario o ya terminó
 *
 * @param {number} idPartida
 * @param {number} idUsuario
 * @param {object} db
 * @returns {Promise<object|null>}
 */
async function touchPartida(
    idPartida,
    idUsuario,
    db = require('../config/database').pool
) {

    const query = `
        UPDATE public.sesiones_simulador

        SET hora_fin = statement_timestamp()

        WHERE id_sesion = $1
            AND id_usuario = $2
            AND actividad_realizada->>'estado' = 'en_curso'

        RETURNING
            id_sesion,
            hora_inicio,
            hora_fin
    `;

    const result = await db.query(
        query,
        [idPartida, idUsuario]
    );

    return result.rows[0] || null;
}

/**
 * Registra el final de una partida en curso
 *
 * Devuelve null si no existe, es de otro usuario o ya terminó
 *
 * @param {number} idPartida
 * @param {number} idUsuario
 * @param {string} estado
 * @param {object} db
 * @returns {Promise<object|null>}
 */
async function finishPartida(
    idPartida,
    idUsuario,
    estado,
    db = require('../config/database').pool
) {

    const query = `
        UPDATE public.sesiones_simulador

        SET hora_fin = statement_timestamp(),
            actividad_realizada = actividad_realizada
                || jsonb_build_object('estado', $3::text)

        WHERE id_sesion = $1
            AND id_usuario = $2
            AND actividad_realizada->>'estado' = 'en_curso'

        RETURNING
            id_sesion,
            hora_inicio,
            hora_fin
    `;

    const result = await db.query(
        query,
        [idPartida, idUsuario, estado]
    );

    return result.rows[0] || null;
}

module.exports = {
    createPartida,
    touchPartida,
    finishPartida
};
