const ZONA = 'America/Guayaquil';

const formatoFecha = new Intl.DateTimeFormat('es-EC', {
    timeZone: ZONA, day: '2-digit', month: '2-digit', year: 'numeric'
});

const formatoHora = new Intl.DateTimeFormat('es-EC', {
    timeZone: ZONA, hour: '2-digit', minute: '2-digit', hourCycle: 'h23'
});

export const fecha = (valor) => formatoFecha.format(new Date(valor));
export const hora = (valor) => formatoHora.format(new Date(valor));

/**
 * Fecha AAAA-MM-DD en Ecuador, hace una cantidad de días
 */
export function fechaIso(diasAtras = 0) {
    const dia = new Date(Date.now() - diasAtras * 24 * 60 * 60 * 1000);

    // en-CA usa el formato AAAA-MM-DD
    return dia.toLocaleDateString('en-CA', { timeZone: ZONA });
}

/**
 * 4330 => «1 h 12 min», 1038 => «17 min 18 s»
 */
export function duracion(segundos) {

    const horas = Math.floor(segundos / 3600);
    const minutos = Math.floor(segundos % 3600 / 60);
    const resto = segundos % 60;

    if (horas) return `${horas} h ${minutos} min`;
    if (minutos) return `${minutos} min ${resto} s`;
    return `${resto} s`;
}

/**
 * «MATEO JOSÉ» => «Mateo José»
 */
export function nombrePropio(texto) {
    return texto
        .trim()
        .toLocaleLowerCase('es')
        .replace(/(^|[\s'-])(\p{L})/gu, (_, antes, letra) =>
            antes + letra.toLocaleUpperCase('es'));
}
