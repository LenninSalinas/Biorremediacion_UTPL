const ROLES = require('../config/roles');

/**
 * Consultas del panel docente
 *
 * Los días se calculan con la hora de Ecuador
 */

const ZONA = 'America/Guayaquil';

/**
 * Prácticas de estudiantes según los filtros
 *
 * $1 desde, $2 hasta, $3 palabras buscadas, $4 estado, $5 rol
 *
 * Una práctica en_curso sin actividad durante cinco minutos se
 * considera interrumpida: se apagó el equipo o se perdió la conexión
 */
const PRACTICAS = `
    WITH todas AS (
        SELECT
            u.id_usuario,
            u.username,
            u.nombres,
            u.apellidos,
            s.id_sesion,
            s.hora_inicio,
            s.hora_fin,
            CASE
                WHEN s.actividad_realizada->>'estado' = 'terminada'
                    THEN 'terminada'
                WHEN s.actividad_realizada->>'estado' = 'en_curso'
                    AND COALESCE(s.hora_fin, s.hora_inicio)
                        > statement_timestamp() - INTERVAL '5 minutes'
                    THEN 'en_curso'
                ELSE 'interrumpida'
            END AS estado

        FROM public.sesiones_simulador AS s

        JOIN public.usuarios AS u
            ON u.id_usuario = s.id_usuario

        WHERE u.rol = $5

            AND s.hora_inicio >=
                $1::date::timestamp AT TIME ZONE '${ZONA}'

            AND s.hora_inicio <
                ($2::date + 1)::timestamp AT TIME ZONE '${ZONA}'

            AND translate(
                lower(concat_ws(
                    ' ',
                    u.nombres,
                    u.apellidos,
                    u.username,
                    u.identificacion
                )),
                'áéíóúüñÁÉÍÓÚÜÑ',
                'aeiouunaeiouun'
            ) LIKE ALL ($3::text[])
    ),
    practicas AS (
        SELECT *
        FROM todas
        WHERE $4::text = 'todas' OR estado = $4
    )
`;

/**
 * Prepara una palabra para buscarla en cualquier posición
 */
function toPattern(palabra) {
    return `%${palabra.replace(/[\\%_]/g, '\\$&')}%`;
}

function getValues(filtros) {
    return [
        filtros.desde,
        filtros.hasta,
        (filtros.palabras || []).map(toPattern),
        filtros.estado,
        ROLES.ESTUDIANTE
    ];
}

/**
 * Totales de las prácticas filtradas
 */
async function getResumen(
    filtros,
    db = require('../config/database').pool
) {

    const result = await db.query(`
        ${PRACTICAS}
        SELECT
            COUNT(DISTINCT id_usuario)::int AS estudiantes,
            COUNT(*)::int AS practicas,
            COUNT(*) FILTER (WHERE estado = 'terminada')::int
                AS terminadas,
            COUNT(*) FILTER (WHERE estado = 'interrumpida')::int
                AS interrumpidas,
            COUNT(*) FILTER (WHERE estado = 'en_curso')::int
                AS en_curso,
            COALESCE(ROUND(AVG(
                EXTRACT(EPOCH FROM hora_fin - hora_inicio)
            )), 0)::int AS duracion_promedio
        FROM practicas
    `, getValues(filtros));

    return result.rows[0];
}

/**
 * Cantidad de prácticas por día, semana o mes, incluidos los vacíos
 */
async function getSerie(
    filtros,
    db = require('../config/database').pool
) {

    const result = await db.query(`
        ${PRACTICAS}
        SELECT
            to_char(periodo, 'YYYY-MM-DD') AS fecha,
            COUNT(id_sesion) FILTER (WHERE estado = 'terminada')::int
                AS terminadas,
            COUNT(id_sesion) FILTER (WHERE estado = 'interrumpida')::int
                AS interrumpidas,
            COUNT(id_sesion) FILTER (WHERE estado = 'en_curso')::int
                AS en_curso

        FROM generate_series(
            date_trunc($6::text, $1::date::timestamp),
            $2::date::timestamp,
            ('1 ' || $6::text)::interval
        ) AS periodo

        LEFT JOIN practicas
            ON date_trunc(
                $6::text,
                hora_inicio AT TIME ZONE '${ZONA}'
            ) = periodo

        GROUP BY periodo
        ORDER BY periodo
    `, [...getValues(filtros), filtros.agrupacion]);

    return result.rows;
}

/**
 * Una página de estudiantes, primero los de práctica más reciente
 */
async function getEstudiantes(
    filtros,
    porPagina,
    db = require('../config/database').pool
) {

    const result = await db.query(`
        ${PRACTICAS}
        SELECT
            id_usuario,
            username,
            nombres,
            apellidos,
            COUNT(*)::int AS practicas,
            COUNT(*) FILTER (WHERE estado = 'terminada')::int
                AS terminadas,
            COALESCE(ROUND(SUM(
                EXTRACT(EPOCH FROM hora_fin - hora_inicio)
            )), 0)::int AS tiempo_total,
            MAX(hora_inicio) AS ultima_practica
        FROM practicas
        GROUP BY id_usuario, username, nombres, apellidos
        ORDER BY ultima_practica DESC, id_usuario
        LIMIT $6 OFFSET $7
    `, [
        ...getValues(filtros),
        porPagina,
        (filtros.pagina - 1) * porPagina
    ]);

    return result.rows;
}

/**
 * Datos de un estudiante, o null si no existe
 */
async function getEstudiante(
    idUsuario,
    db = require('../config/database').pool
) {

    const result = await db.query(`
        SELECT
            id_usuario,
            username,
            identificacion,
            nombres,
            apellidos
        FROM public.usuarios
        WHERE id_usuario = $1
            AND rol = $2
    `, [idUsuario, ROLES.ESTUDIANTE]);

    return result.rows[0] || null;
}

/**
 * Prácticas de un estudiante, primero las más recientes
 */
async function getPracticasEstudiante(
    idUsuario,
    filtros,
    limite,
    db = require('../config/database').pool
) {

    const result = await db.query(`
        ${PRACTICAS}
        SELECT
            id_sesion,
            hora_inicio,
            hora_fin,
            estado,
            ROUND(EXTRACT(EPOCH FROM hora_fin - hora_inicio))::int
                AS duracion
        FROM practicas
        WHERE id_usuario = $6
        ORDER BY hora_inicio DESC
        LIMIT $7
    `, [
        ...getValues({ ...filtros, palabras: [] }),
        idUsuario,
        limite
    ]);

    return result.rows;
}

module.exports = {
    getResumen,
    getSerie,
    getEstudiantes,
    getEstudiante,
    getPracticasEstudiante
};
