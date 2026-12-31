export const URL_LOGIN = '/login.html';
export const URL_SIMULADOR = '/simulador.html';
export const URL_DOCENTE = '/docente.html';

export function esDocente(perfil) {
    return perfil.role.code === 'docente';
}

/**
 * Página a la que entra cada usuario después de iniciar sesión
 */
export function paginaInicial(perfil) {
    return esDocente(perfil) ? URL_DOCENTE : URL_SIMULADOR;
}
