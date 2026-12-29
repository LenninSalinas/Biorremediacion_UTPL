import { authApi } from '../api/auth.api.mjs';

// Provisional: se cambiará por la página propia del simulador
// cuando la build se sirva con URLs firmadas
const URL_SIMULADOR = '/simulador.html';

// Capturo los elementos del html
const formLogin = document.getElementById('formLogin');
const inputCorreo = document.getElementById('inputCorreo');
const inputClave = document.getElementById('inputClave');
const btnIniciarSesion = document.getElementById('btnIniciarSesion');
const mensajeError = document.getElementById('mensajeError');
const btnToggleClave = document.getElementById('btnToggleClave');

function mostrarError(mensaje) {
    mensajeError.style.color = "#ff6b6b";
    mensajeError.innerText = mensaje;
}

// La identidad y el rol los da ahora la sesión del servidor:
// se borran los datos que guardaban las versiones anteriores
try {
    [
        "userName", "userFirstName", "userRole", "userPermissions",
        "userGenere", "userIdentification", "sesion_activa"
    ].forEach(clave => localStorage.removeItem(clave));
} catch {
    // El navegador puede tener bloqueado el almacenamiento
}

// Si ya hay una sesión abierta, entra directo al simulador
authApi.getSession()
    .then(perfil => {
        if (perfil) window.location.replace(URL_SIMULADOR);
    })
    .catch(() => {
        // Si no se puede comprobar, queda el formulario para iniciar sesión
    });

// Mostrar/ ocultar contraseña
btnToggleClave.addEventListener('click', () => {
    const icono = btnToggleClave.querySelector('i');
    if (inputClave.type === 'password') {
        inputClave.type = 'text';
        icono.classList.remove('bx-show');
        icono.classList.add('bx-hide');
    } else {
        inputClave.type = 'password';
        icono.classList.remove('bx-hide');
        icono.classList.add('bx-show');
    }
});

// Al pulsar el botón o la tecla Enter
formLogin.addEventListener('submit', async (evento) => {

    evento.preventDefault();

    // limpiar cualquier error previo
    mensajeError.innerText = "";

    const correo = inputCorreo.value.trim().toLowerCase();
    // La contraseña se envía tal cual: puede contener espacios
    const clave = inputClave.value;

    // Validaciones
    // Que no esten vacios
    if (correo === "" || clave === "") {
        mostrarError("Por favor, ingresa tu correo y contraseña.");
        return;
    }

    // Que sea de la UTPL
    if (!correo.endsWith("@utpl.edu.ec")) {
        mostrarError("Acceso denegado. Debes usar correo institucional UTPL.");
        return;
    }

    // Cambiar el botón para que el usuario sepa que está cargando
    btnIniciarSesion.innerText = "Iniciando...";
    btnIniciarSesion.disabled = true;

    try {

        // Extraemos solo el nombre del usuario
        await authApi.login(correo.split('@')[0], clave);

        mensajeError.style.color = "#4ade80";
        mensajeError.innerText = "¡Bienvenido! Cargando simulador...";
        window.location.replace(URL_SIMULADOR);

    } catch (error) {

        // Mensaje real del servidor: credenciales, servicio caído, demasiados intentos...
        mostrarError(error.message);
        btnIniciarSesion.innerText = "Iniciar Sesión";
        btnIniciarSesion.disabled = false;
    }
});

// Si se vuelve del simulador con el botón Atrás, el formulario queda listo otra vez
window.addEventListener('pageshow', (evento) => {
    if (evento.persisted) window.location.reload();
});
