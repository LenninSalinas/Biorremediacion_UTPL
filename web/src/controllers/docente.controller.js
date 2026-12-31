const docenteRepository = require(
    '../repositories/docente.repository'
);

const {
    parseFiltros
} = require('../validators/docente.validator');

const {
    parseIdPartida: parseId
} = require('../validators/partidas.validator');

const ESTUDIANTES_POR_PAGINA = 10;
const MAX_PRACTICAS_DETALLE = 100;
const DOMINIO_CORREO = '@utpl.edu.ec';

function sendInvalidFilters(res) {
    return res.status(400).json({
        errorMessage: 'Revisa las fechas y los filtros.'
    });
}

function sendDatabaseError(res, error) {

    console.error('Error en la consulta docente:', error.name);

    return res.status(503).json({
        errorMessage: 'No se pudieron consultar las prácticas.'
    });
}

/**
 * Resumen, gráfico y página de estudiantes según los filtros
 */
async function consultarPracticasController(req, res) {

    const filtros = parseFiltros(req.body);

    if (!filtros) return sendInvalidFilters(res);

    try {

        const [resumen, serie, estudiantes] = await Promise.all([
            docenteRepository.getResumen(filtros),
            docenteRepository.getSerie(filtros),
            docenteRepository.getEstudiantes(
                filtros,
                ESTUDIANTES_POR_PAGINA
            )
        ]);

        return res.status(200).json({
            resumen: {
                estudiantes: resumen.estudiantes,
                practicas: resumen.practicas,
                terminadas: resumen.terminadas,
                interrumpidas: resumen.interrumpidas,
                enCurso: resumen.en_curso,
                duracionPromedio: resumen.duracion_promedio
            },
            agrupacion: filtros.agrupacion,
            serie: serie.map(fila => ({
                fecha: fila.fecha,
                terminadas: fila.terminadas,
                interrumpidas: fila.interrumpidas,
                enCurso: fila.en_curso
            })),
            pagina: filtros.pagina,
            porPagina: ESTUDIANTES_POR_PAGINA,
            estudiantes: estudiantes.map(fila => ({
                id: fila.id_usuario,
                nombres: fila.nombres || '',
                apellidos: fila.apellidos || '',
                correo: fila.username + DOMINIO_CORREO,
                practicas: fila.practicas,
                terminadas: fila.terminadas,
                tiempoTotal: fila.tiempo_total,
                ultimaPractica: fila.ultima_practica
            }))
        });

    } catch (error) {

        return sendDatabaseError(res, error);
    }
}

/**
 * Datos de un estudiante y sus prácticas
 */
async function consultarEstudianteController(req, res) {

    const filtros = parseFiltros(req.body);

    if (!filtros) return sendInvalidFilters(res);

    const idUsuario = parseId(req.params.id);

    try {

        const estudiante = idUsuario &&
            await docenteRepository.getEstudiante(idUsuario);

        if (!estudiante) {
            return res.status(404).json({
                errorMessage: 'No se encontró al estudiante.'
            });
        }

        const practicas = await docenteRepository
            .getPracticasEstudiante(
                idUsuario,
                filtros,
                MAX_PRACTICAS_DETALLE
            );

        return res.status(200).json({
            nombres: estudiante.nombres || '',
            apellidos: estudiante.apellidos || '',
            correo: estudiante.username + DOMINIO_CORREO,
            cedula: estudiante.identificacion,
            practicas: practicas.map(fila => ({
                id: fila.id_sesion,
                horaInicio: fila.hora_inicio,
                horaFin: fila.hora_fin,
                duracion: fila.duracion,
                estado: fila.estado
            }))
        });

    } catch (error) {

        return sendDatabaseError(res, error);
    }
}

module.exports = {
    consultarPracticasController,
    consultarEstudianteController
};
