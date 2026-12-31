const ESTADOS = ['todas', 'terminada', 'interrumpida', 'en_curso'];

// Tres años: suficiente para varios periodos académicos
const MAX_DIAS = 1096;
const MAX_BUSQUEDA = 100;
const MAX_PALABRAS = 6;
const MAX_PAGINA = 100000;

const DIA_MS = 24 * 60 * 60 * 1000;

/**
 * Convierte una fecha AAAA-MM-DD en milisegundos
 *
 * Devuelve null si no existe en el calendario
 */
function parseFecha(value) {

    if (
        typeof value !== 'string' ||
        !/^20\d{2}-\d{2}-\d{2}$/.test(value)
    ) {
        return null;
    }

    const fecha = new Date(`${value}T00:00:00Z`);

    // Rechaza fechas como 2026-02-31
    if (
        Number.isNaN(fecha.getTime()) ||
        fecha.toISOString().slice(0, 10) !== value
    ) {
        return null;
    }

    return fecha.getTime();
}

/**
 * Convierte la búsqueda en palabras sin tildes ni dominio de correo
 *
 * «Sánchez jperez@utpl.edu.ec» => ['sanchez', 'jperez']
 */
function parseBusqueda(value) {
    return value
        .normalize('NFD')
        .replace(/[\u0300-\u036f]/g, '')
        .toLowerCase()
        .split(/\s+/)
        .map(palabra => palabra.replace(/@.*$/, ''))
        .filter(Boolean)
        .slice(0, MAX_PALABRAS);
}

/**
 * Agrupa el gráfico para que nunca tenga demasiadas barras
 */
function getAgrupacion(dias) {
    if (dias <= 45) return 'day';
    if (dias <= 200) return 'week';
    return 'month';
}

/**
 * Valida los filtros del panel docente
 *
 * Devuelve null si alguno no es válido
 *
 * @param {object} data
 * @returns {object|null}
 */
function parseFiltros(data) {

    if (!data || typeof data !== 'object' || Array.isArray(data)) {
        return null;
    }

    const {
        desde,
        hasta,
        buscar = '',
        estado = 'todas',
        pagina = 1
    } = data;

    const inicio = parseFecha(desde);
    const fin = parseFecha(hasta);

    if (inicio === null || fin === null || inicio > fin) return null;

    const dias = (fin - inicio) / DIA_MS + 1;

    if (dias > MAX_DIAS) return null;

    if (typeof buscar !== 'string' || buscar.length > MAX_BUSQUEDA) {
        return null;
    }

    if (!ESTADOS.includes(estado)) return null;

    if (
        !Number.isInteger(pagina) ||
        pagina < 1 ||
        pagina > MAX_PAGINA
    ) {
        return null;
    }

    return {
        desde,
        hasta,
        palabras: parseBusqueda(buscar),
        estado,
        pagina,
        agrupacion: getAgrupacion(dias)
    };
}

module.exports = {
    parseFiltros
};
