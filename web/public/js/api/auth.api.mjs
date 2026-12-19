/**
 * Error generado durante una peticion
 * a la API de autenticacion.
 */
export class AuthApiError extends Error {

    constructor(status, message) {

        super(message);

        this.name = 'AuthApiError';
        this.status = status;
    }
}

/**
 * Servicio de autenticacion del frontend
 *
 * No almacena tokens, usuarios ni permisos
 * en localStorage o sessionStorage
 */
export function createAuthApi(
    fetchImpl = (...args) => globalThis.fetch(...args)
) {

    /**
     * Ejecuta una peticion al backend
     */
    async function request(url, options = {}) {

        let response;

        try {

            response = await fetchImpl(url, {

                ...options,

                credentials: 'same-origin',
                cache: 'no-store',
                redirect: 'error',

                headers: {
                    Accept: 'application/json',
                    ...options.headers
                }
            });

        } catch {

            throw new AuthApiError(
                0,
                'No fue posible conectar con el servidor.'
            );
        }

        return response;
    }

    /**
     * Procesa una respuesta que contiene un perfil
     */
    async function readProfile(response) {

        const data = await response.json().catch(() => null);

        if (!response.ok) {

            throw new AuthApiError(
                response.status,
                typeof data?.errorMessage === 'string'
                    ? data.errorMessage
                    : 'No fue posible completar la solicitud.'
            );
        }

        if (
            !data ||
            typeof data.firstName !== 'string' ||
            !data.firstName.trim() ||
            typeof data.lastName !== 'string' ||
            typeof data.role?.code !== 'string' ||
            !data.role.code.trim()
        ) {

            throw new AuthApiError(
                502,
                'El servidor devolvio una respuesta invalida.'
            );
        }

        return {
            firstName: data.firstName,
            lastName: data.lastName,
            role: {
                code: data.role.code
            },
            expiresAt: data.expiresAt ?? null
        };
    }

    /**
     * Inicia una sesion institucional
     */
    async function login(username, password) {

        const response = await request('/api/login-proxy', {

            method: 'POST',

            headers: {
                'Content-Type': 'application/json',
                'X-CSRF-Protection': '1'
            },

            body: JSON.stringify({
                username,
                password
            })
        });

        return readProfile(response);
    }

    /**
     * Consulta la sesion autenticada
     *
     * Devuelve null si no existe una sesion valida
     */
    async function getSession() {

        const response = await request('/api/session', {
            method: 'GET'
        });

        if (response.status === 401) {

            return null;
        }

        return readProfile(response);
    }

    /**
     * Solicita el cierre de sesion al servidor
     */
    async function logout() {

        const response = await request('/api/logout', {

            method: 'POST',

            headers: {
                'X-CSRF-Protection': '1'
            }
        });

        if (response.status === 204) {

            return;
        }

        const data = await response.json().catch(() => null);

        throw new AuthApiError(
            response.status,
            typeof data?.errorMessage === 'string'
                ? data.errorMessage
                : 'No fue posible cerrar la sesion.'
        );
    }

    return Object.freeze({
        login,
        getSession,
        logout
    });
}

// Instancia utilizada por el frontend
export const authApi = createAuthApi();
