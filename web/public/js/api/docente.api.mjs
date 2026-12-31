/**
 * Error generado durante una consulta del panel docente
 */
export class DocenteApiError extends Error {

    constructor(status, message) {

        super(message);

        this.name = 'DocenteApiError';
        this.status = status;
    }
}

async function consultar(url, filtros) {

    let response;

    try {

        response = await fetch(url, {
            method: 'POST',
            credentials: 'same-origin',
            cache: 'no-store',
            redirect: 'error',
            headers: {
                Accept: 'application/json',
                'Content-Type': 'application/json',
                'X-CSRF-Protection': '1'
            },
            body: JSON.stringify(filtros)
        });

    } catch {

        throw new DocenteApiError(
            0,
            'No fue posible conectar con el servidor. Revisa tu conexión.'
        );
    }

    const data = await response.json().catch(() => null);

    if (!response.ok || !data) {

        throw new DocenteApiError(
            response.status,
            data?.errorMessage || 'No se pudieron consultar las prácticas.'
        );
    }

    return data;
}

export const docenteApi = Object.freeze({
    practicas: (filtros) =>
        consultar('/api/docente/practicas', filtros),
    estudiante: (id, filtros) =>
        consultar(`/api/docente/estudiantes/${id}`, filtros)
});
