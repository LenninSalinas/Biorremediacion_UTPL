const MAX_ID_POSTGRES = 2147483647;

// Terminada: el estudiante pulsó «Terminar práctica»
// Interrumpida: cerró la ventana o la sesión mientras jugaba
const ESTADOS_FINALES = ['terminada', 'interrumpida'];

/**
 * Convierte el identificador de la URL en un número
 *
 * Devuelve null si no es válido
 *
 * @param {string} value
 * @returns {number|null}
 */
function parseIdPartida(value) {

    if (!/^[1-9]\d{0,9}$/.test(value)) {
        return null;
    }

    const id = Number(value);

    return id <= MAX_ID_POSTGRES ? id : null;
}

/**
 * Comprueba el estado final de una partida
 */
function isEstadoFinal(value) {
    return ESTADOS_FINALES.includes(value);
}

module.exports = {
    parseIdPartida,
    isEstadoFinal
};
