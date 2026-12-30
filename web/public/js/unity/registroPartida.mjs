import { partidasApi } from '../api/partidas.api.mjs';

const INTERVALO_MS = 60 * 1000;

/**
 * Registra el inicio y el fin de cada práctica
 *
 * Unity avisa con los eventos biorremediacion:inicio y
 * biorremediacion:fin
 *
 * @param {object} opciones
 * @param {(mensaje: string) => void} opciones.alAvisar
 *        Recibe un texto para el estudiante, o '' si todo va bien
 */
export function crearRegistroPartida({
    alAvisar,
    api = partidasApi,
    ventana = globalThis.window
}) {

    // Práctica en curso: { id, registrando } o null
    let partida = null;
    let reloj = null;

    function detener() {
        ventana.clearInterval(reloj);
        partida = null;
    }

    function avisarError(error) {
        alAvisar(
            error.status === 401
                ? 'Tu sesión terminó y la práctica dejó de registrarse. Vuelve a iniciar sesión.'
                : 'No se pudo registrar tu práctica. Se intentará de nuevo en un minuto.'
        );
    }

    async function registrarInicio(actual) {

        try {

            const { id } = await api.iniciar();
            actual.id = id;
            alAvisar('');

        } catch (error) {

            avisarError(error);
            if (error.status === 401 && partida === actual) detener();
        }
    }

    async function iniciar() {

        // Si quedó una práctica abierta, se cierra antes de empezar otra
        if (partida) finalizar('interrumpida');

        const actual = { id: null, registrando: null };

        partida = actual;
        reloj = ventana.setInterval(registrarActividad, INTERVALO_MS);

        actual.registrando = registrarInicio(actual);
        await actual.registrando;
    }

    // Cada minuto: mantiene la sesión activa y guarda la última hora de juego
    async function registrarActividad() {

        const actual = partida;

        if (!actual) return;

        // Si falló el registro del inicio, se intenta otra vez
        if (!actual.id) {
            await actual.registrando;
            if (!actual.id && partida === actual) {
                actual.registrando = registrarInicio(actual);
                await actual.registrando;
            }
            return;
        }

        try {

            await api.actividad(actual.id);
            alAvisar('');

        } catch (error) {

            // La práctica pudo terminar mientras se enviaba el aviso
            if (partida !== actual) return;

            avisarError(error);
            if (error.status === 401 || error.status === 404) detener();
        }
    }

    /**
     * @param {'terminada'|'interrumpida'} estado
     */
    async function finalizar(estado) {

        const actual = partida;

        if (!actual) return;

        detener();

        // Espera el id solo si el inicio todavía se está registrando
        if (!actual.id) await actual.registrando;
        if (!actual.id) return;

        try {

            await api.finalizar(actual.id, estado);

        } catch {

            alAvisar(
                'No se pudo guardar el final de la práctica. Quedó registrada tu última hora de actividad.'
            );
        }
    }

    ventana.addEventListener('biorremediacion:inicio', iniciar);

    ventana.addEventListener('biorremediacion:fin', () => {
        finalizar('terminada');
    });

    // El navegador pregunta antes de salir si hay una práctica en curso
    ventana.addEventListener('beforeunload', (evento) => {
        if (partida) evento.preventDefault();
    });

    // Último momento antes de que el navegador destruya la página
    ventana.addEventListener('pagehide', () => {
        finalizar('interrumpida');
    });

    return Object.freeze({ finalizar });
}
