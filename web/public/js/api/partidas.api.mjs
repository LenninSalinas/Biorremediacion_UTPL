/**
 * Error generado durante una petición a la API de partidas
 */
export class PartidasApiError extends Error {

    constructor(status, message) {

        super(message);

        this.name = 'PartidasApiError';
        this.status = status;
    }
}

/**
 * Registro de las prácticas en el servidor
 */
export function createPartidasApi(
    fetchImpl = (...args) => globalThis.fetch(...args)
) {

    async function post(url, body = {}) {

        let response;

        try {

            response = await fetchImpl(url, {
                method: 'POST',
                credentials: 'same-origin',
                cache: 'no-store',
                redirect: 'error',

                // El navegador completa el envío aunque se cierre la ventana
                keepalive: true,

                headers: {
                    Accept: 'application/json',
                    'Content-Type': 'application/json',
                    'X-CSRF-Protection': '1'
                },

                body: JSON.stringify(body)
            });

        } catch {

            throw new PartidasApiError(
                0,
                'No fue posible conectar con el servidor.'
            );
        }

        const data = await response.json().catch(() => null);

        if (!response.ok || !Number.isInteger(data?.id)) {

            throw new PartidasApiError(
                response.ok ? 502 : response.status,
                typeof data?.errorMessage === 'string'
                    ? data.errorMessage
                    : 'No se pudo registrar la práctica.'
            );
        }

        return data;
    }

    return Object.freeze({
        iniciar: () => post('/api/partidas'),
        actividad: (id) => post(`/api/partidas/${id}/actividad`),
        finalizar: (id, estado) =>
            post(`/api/partidas/${id}/finalizar`, { estado })
    });
}

// Instancia utilizada por el frontend
export const partidasApi = createPartidasApi();
