const partidasRepository = require(
    '../repositories/partidas.repository'
);

const {
    parseIdPartida,
    isEstadoFinal
} = require('../validators/partidas.validator');

/**
 * Datos públicos de una partida
 */
function toResponse(partida) {
    return {
        id: partida.id_sesion,
        horaInicio: partida.hora_inicio,
        horaFin: partida.hora_fin
    };
}

function sendDatabaseError(res, error) {

    console.error('Error al registrar la partida:', error.name);

    return res.status(503).json({
        errorMessage: 'No se pudo registrar la práctica.'
    });
}

function sendNotFound(res) {
    return res.status(404).json({
        errorMessage: 'La práctica no existe o ya terminó.'
    });
}

/**
 * Registra la hora de inicio
 */
async function iniciarPartidaController(req, res) {

    try {

        const partida = await partidasRepository.createPartida(
            req.auth.idUsuario
        );

        return res.status(201).json(toResponse(partida));

    } catch (error) {

        return sendDatabaseError(res, error);
    }
}

/**
 * Actualiza la hora de fin provisional mientras se juega
 */
async function actividadPartidaController(req, res) {

    const idPartida = parseIdPartida(req.params.id);

    if (!idPartida) return sendNotFound(res);

    try {

        const partida = await partidasRepository.touchPartida(
            idPartida,
            req.auth.idUsuario
        );

        if (!partida) return sendNotFound(res);

        return res.status(200).json(toResponse(partida));

    } catch (error) {

        return sendDatabaseError(res, error);
    }
}

/**
 * Registra la hora de fin definitiva
 */
async function finalizarPartidaController(req, res) {

    const idPartida = parseIdPartida(req.params.id);

    if (!idPartida) return sendNotFound(res);

    const estado = req.body?.estado;

    if (!isEstadoFinal(estado)) {
        return res.status(400).json({
            errorMessage: 'El estado de la práctica no es válido.'
        });
    }

    try {

        const partida = await partidasRepository.finishPartida(
            idPartida,
            req.auth.idUsuario,
            estado
        );

        if (!partida) return sendNotFound(res);

        return res.status(200).json(toResponse(partida));

    } catch (error) {

        return sendDatabaseError(res, error);
    }
}

module.exports = {
    iniciarPartidaController,
    actividadPartidaController,
    finalizarPartidaController
};
