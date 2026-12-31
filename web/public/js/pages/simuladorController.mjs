import { authApi } from '../api/auth.api.mjs';
import { crearRegistroPartida } from '../unity/registroPartida.mjs';
import { esDocente } from '../utils/rutas.mjs';

const URL_LOGIN = '/login.html';

const estadoSesion = document.getElementById('estadoSesion');
const textoEstado = document.getElementById('textoEstado');
const btnReintentar = document.getElementById('btnReintentar');
const contenido = document.getElementById('contenido');
const mensajeError = document.getElementById('mensajeError');

const menuUsuario = document.getElementById('menuUsuario');
const inicialesUsuario = document.getElementById('inicialesUsuario');
const nombreUsuario = document.getElementById('nombreUsuario');
const btnCerrarSesion = document.getElementById('btnCerrarSesion');

const tablero = document.getElementById('tablero');
const zonaJuego = document.getElementById('zonaJuego');
const btnPaneles = document.getElementById('btnPaneles');
const textoPaneles = document.getElementById('textoPaneles');
const btnPantallaCompleta = document.getElementById('btnPantallaCompleta');

// Escucha los avisos de Unity y registra el inicio y el fin de la práctica
const registroPartida = crearRegistroPartida({
    alAvisar: (mensaje) => {
        mensajeError.textContent = mensaje;
    }
});

function irAlLogin() {
    // replace: el botón Atrás no regresa a una página sin sesión
    window.location.replace(URL_LOGIN);
}

// ---------- Sesión ----------

function mostrarUsuario(perfil) {

    // Solo el primer nombre y el primer apellido
    const nombre = perfil.firstName.trim().split(/\s+/)[0];
    const apellido = perfil.lastName.trim().split(/\s+/)[0];

    nombreUsuario.textContent = `${nombre} ${apellido}`.trim();
    inicialesUsuario.textContent =
        (nombre.charAt(0) + apellido.charAt(0)).toUpperCase();
}

async function cargarSesion() {

    textoEstado.textContent = 'Comprobando tu sesión…';
    btnReintentar.hidden = true;

    try {

        const perfil = await authApi.getSession();

        if (!perfil) {
            irAlLogin();
            return;
        }

        mostrarUsuario(perfil);
        document.getElementById('enlacePanel').hidden = !esDocente(perfil);
        estadoSesion.hidden = true;
        contenido.hidden = false;

    } catch {

        textoEstado.textContent =
            'No se pudo comprobar tu sesión. Revisa tu conexión e inténtalo de nuevo.';
        btnReintentar.hidden = false;
    }
}

btnReintentar.addEventListener('click', cargarSesion);

btnCerrarSesion.addEventListener('click', async () => {

    mensajeError.textContent = '';
    btnCerrarSesion.disabled = true;

    try {

        // Primero se guarda la práctica: después ya no habrá sesión
        await registroPartida.finalizar('interrumpida');
        await authApi.logout();
        irAlLogin();

    } catch {

        mensajeError.textContent =
            'No se pudo cerrar la sesión. Inténtalo de nuevo.';
        btnCerrarSesion.disabled = false;
    }
});

// El menú del usuario se cierra al hacer clic fuera o con Esc
document.addEventListener('click', (evento) => {
    if (!menuUsuario.contains(evento.target)) menuUsuario.open = false;
});

menuUsuario.addEventListener('keydown', (evento) => {
    if (evento.key !== 'Escape') return;
    menuUsuario.open = false;
    menuUsuario.querySelector('summary').focus();
});

// ---------- Tamaño del juego ----------

btnPaneles.addEventListener('click', () => {
    const ocultos = tablero.classList.toggle('sin-paneles');
    btnPaneles.setAttribute('aria-pressed', String(ocultos));
    textoPaneles.textContent =
        ocultos ? 'Mostrar controles' : 'Ocultar controles';
});

btnPantallaCompleta.addEventListener('click', () => {
    zonaJuego.requestFullscreen().catch(() => {
        mensajeError.textContent =
            'Tu navegador no permitió abrir la pantalla completa.';
    });
});

// Al volver con el botón Atrás, el navegador puede restaurar la página
// desde su memoria: se vuelve a comprobar la sesión
window.addEventListener('pageshow', (evento) => {
    if (evento.persisted) window.location.reload();
});

cargarSesion();
