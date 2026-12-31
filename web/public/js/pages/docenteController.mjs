import { authApi } from '../api/auth.api.mjs';
import { docenteApi } from '../api/docente.api.mjs';
import {
    dibujarAnillo,
    dibujarBarras,
    dibujarLeyenda,
    estadosVisibles
} from '../components/graficos.mjs';
import { crear } from '../utils/dom.mjs';
import {
    duracion,
    fecha,
    fechaIso,
    hora,
    nombrePropio
} from '../utils/formato.mjs';
import { URL_LOGIN, URL_SIMULADOR, esDocente } from '../utils/rutas.mjs';

const ESPERA_BUSQUEDA_MS = 350;

const TITULOS_BARRAS = {
    day: 'Prácticas por día',
    week: 'Prácticas por semana',
    month: 'Prácticas por mes'
};

const NOMBRES_ESTADO = {
    terminada: { clase: 'terminada', nombre: 'Terminada' },
    interrumpida: { clase: 'interrumpida', nombre: 'Interrumpida' },
    en_curso: { clase: 'en-curso', nombre: 'En curso' }
};

const $ = (id) => document.getElementById(id);

const mensajeError = $('mensajeError');
const resultados = $('resultados');
const menuUsuario = $('menuUsuario');
const detalle = $('detalle');

const filtroBuscar = $('filtroBuscar');
const filtroDesde = $('filtroDesde');
const filtroHasta = $('filtroHasta');
const filtroEstado = $('filtroEstado');

let ultimosDatos = null;
let numeroConsulta = 0;
let esperaBusqueda = null;

// ---------- Sesión ----------

async function cargarSesion() {

    $('textoEstado').textContent = 'Comprobando tu sesión…';
    $('btnReintentar').hidden = true;

    let perfil;

    try {

        perfil = await authApi.getSession();

    } catch {

        $('textoEstado').textContent =
            'No se pudo comprobar tu sesión. Revisa tu conexión e inténtalo de nuevo.';
        $('btnReintentar').hidden = false;
        return;
    }

    if (!perfil) {
        window.location.replace(URL_LOGIN);
        return;
    }

    // El servidor también lo impide: aquí solo se evita una página vacía
    if (!esDocente(perfil)) {
        window.location.replace(URL_SIMULADOR);
        return;
    }

    const nombre = nombrePropio(perfil.firstName).split(' ')[0];
    const apellido = nombrePropio(perfil.lastName).split(' ')[0];

    $('nombreUsuario').textContent = `${nombre} ${apellido}`.trim();
    $('inicialesUsuario').textContent = nombre.charAt(0) + apellido.charAt(0);

    $('estadoSesion').hidden = true;
    $('contenido').hidden = false;

    // Al entrar se muestran los últimos 30 días
    filtroDesde.value = fechaIso(29);
    filtroHasta.value = fechaIso();

    consultar();
}

$('btnReintentar').addEventListener('click', cargarSesion);

$('btnCerrarSesion').addEventListener('click', async (evento) => {

    const boton = evento.currentTarget;

    boton.disabled = true;

    try {

        await authApi.logout();
        window.location.replace(URL_LOGIN);

    } catch {

        mensajeError.textContent =
            'No se pudo cerrar la sesión. Inténtalo de nuevo.';
        boton.disabled = false;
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

// ---------- Consulta ----------

function leerFiltros() {
    return {
        desde: filtroDesde.value,
        hasta: filtroHasta.value,
        buscar: filtroBuscar.value.trim(),
        estado: filtroEstado.value
    };
}

function mostrarFallo(error) {

    if (error.status === 401) {
        window.location.replace(URL_LOGIN);
        return;
    }

    mensajeError.textContent = error.message;
}

async function consultar(pagina = 1) {

    clearTimeout(esperaBusqueda);

    const filtros = leerFiltros();

    if (!filtros.desde || !filtros.hasta) {
        mensajeError.textContent = 'Elige las dos fechas.';
        return;
    }

    if (filtros.desde > filtros.hasta) {
        mensajeError.textContent =
            'La fecha «Desde» no puede ser posterior a «Hasta».';
        return;
    }

    // Si llega tarde la respuesta de una consulta anterior, se ignora
    const consulta = ++numeroConsulta;

    resultados.setAttribute('aria-busy', 'true');

    try {

        const datos = await docenteApi.practicas({ ...filtros, pagina });

        if (consulta !== numeroConsulta) return;

        mensajeError.textContent = '';
        ultimosDatos = datos;
        mostrarDatos(datos);

    } catch (error) {

        if (consulta === numeroConsulta) mostrarFallo(error);

    } finally {

        if (consulta === numeroConsulta) {
            resultados.setAttribute('aria-busy', 'false');
        }
    }
}

for (const filtro of [filtroDesde, filtroHasta, filtroEstado]) {
    filtro.addEventListener('change', () => consultar());
}

// Espera a que el docente deje de escribir
filtroBuscar.addEventListener('input', () => {
    clearTimeout(esperaBusqueda);
    esperaBusqueda = setTimeout(consultar, ESPERA_BUSQUEDA_MS);
});

$('filtros').addEventListener('submit', (evento) => {
    evento.preventDefault();
    consultar();
});

// ---------- Resultados ----------

function mostrarGraficos({ resumen, serie, agrupacion }) {

    const estados = estadosVisibles(resumen);

    $('tituloBarras').textContent = TITULOS_BARRAS[agrupacion];
    dibujarLeyenda($('leyendaBarras'), estados);
    dibujarBarras($('graficoBarras'), serie, agrupacion, estados);
    dibujarAnillo($('graficoAnillo'), resumen, estados);
}

function crearFilaEstudiante(estudiante) {

    const fila = crear('tr');
    const celdaNombre = crear('td');
    const boton = crear(
        'button',
        'btn-estudiante',
        nombrePropio(`${estudiante.nombres} ${estudiante.apellidos}`)
    );

    boton.type = 'button';
    celdaNombre.append(boton);

    fila.append(
        celdaNombre,
        crear('td', '', estudiante.correo),
        crear('td', 'numero', String(estudiante.practicas)),
        crear('td', 'numero', String(estudiante.terminadas)),
        crear('td', 'numero', duracion(estudiante.tiempoTotal)),
        crear('td', '', fecha(estudiante.ultimaPractica))
    );

    // Incluye los clics en el botón del nombre
    fila.addEventListener('click', () => abrirDetalle(estudiante.id));

    return fila;
}

/**
 * Páginas que se muestran: la primera, la última y las cercanas
 */
function elegirPaginas(actual, ultima) {
    return Array.from({ length: ultima }, (_, i) => i + 1)
        .filter(n => n === 1 || n === ultima || Math.abs(n - actual) <= 1);
}

function crearBotonPagina(texto, pagina, deshabilitado = false) {
    const boton = crear('button', '', texto);
    boton.type = 'button';
    boton.disabled = deshabilitado;
    boton.addEventListener('click', () => consultar(pagina));
    return boton;
}

function mostrarPaginas({ resumen, pagina, porPagina, estudiantes }) {

    const total = resumen.estudiantes;
    const ultima = Math.max(1, Math.ceil(total / porPagina));
    const primero = (pagina - 1) * porPagina + 1;

    $('textoPaginas').textContent = estudiantes.length
        ? `${primero}–${primero + estudiantes.length - 1} de ${total} estudiantes`
        : '0 estudiantes';

    const botones = [];
    let anterior = 0;

    for (const numero of elegirPaginas(pagina, ultima)) {
        if (numero - anterior > 1) botones.push(crear('span', '', '…'));

        const boton = crearBotonPagina(String(numero), numero);
        if (numero === pagina) boton.setAttribute('aria-current', 'page');

        botones.push(boton);
        anterior = numero;
    }

    $('paginas').hidden = ultima === 1;
    $('paginas').replaceChildren(
        crearBotonPagina('Anterior', pagina - 1, pagina === 1),
        ...botones,
        crearBotonPagina('Siguiente', pagina + 1, pagina === ultima)
    );
}

function mostrarDatos(datos) {

    const { resumen, estudiantes } = datos;

    $('totalEstudiantes').textContent = resumen.estudiantes;
    $('totalPracticas').textContent = resumen.practicas;
    $('duracionPromedio').textContent = resumen.practicas
        ? duracion(resumen.duracionPromedio)
        : '–';

    mostrarGraficos(datos);

    $('filasEstudiantes').replaceChildren(
        ...estudiantes.map(crearFilaEstudiante)
    );
    $('sinResultados').hidden = estudiantes.length > 0;

    mostrarPaginas(datos);
}

// Al cambiar el ancho, se recalcula cuántas fechas caben en el gráfico
let anchoAnterior = 0;

new ResizeObserver(([entrada]) => {
    const ancho = Math.round(entrada.contentRect.width);
    if (!ultimosDatos || ancho === anchoAnterior) return;
    anchoAnterior = ancho;
    mostrarGraficos(ultimosDatos);
}).observe($('graficoBarras'));

// ---------- Detalle de un estudiante ----------

function crearFilaPractica(practica) {

    const { clase, nombre } = NOMBRES_ESTADO[practica.estado];
    const fila = crear('tr');
    const celdaEstado = crear('td');
    const estado = crear('span', 'estado');

    estado.append(crear('span', `muestra ${clase}`), nombre);
    celdaEstado.append(estado);

    fila.append(
        crear('td', '', fecha(practica.horaInicio)),
        crear('td', '', hora(practica.horaInicio)),
        crear('td', '', practica.horaFin ? hora(practica.horaFin) : '–'),
        crear('td', 'numero',
            practica.duracion === null ? '–' : duracion(practica.duracion)),
        celdaEstado
    );

    return fila;
}

async function abrirDetalle(id) {

    const { desde, hasta, estado } = leerFiltros();

    try {

        const datos = await docenteApi.estudiante(
            id,
            { desde, hasta, estado }
        );

        $('detalleNombre').textContent =
            nombrePropio(`${datos.nombres} ${datos.apellidos}`);
        $('detalleDatos').textContent =
            `${datos.correo}\nCédula: ${datos.cedula || 'no registrada'}`;
        $('filasDetalle').replaceChildren(
            ...datos.practicas.map(crearFilaPractica)
        );

        mensajeError.textContent = '';
        if (!detalle.open) detalle.showModal();

    } catch (error) {

        mostrarFallo(error);
    }
}

$('btnCerrarDetalle').addEventListener('click', () => detalle.close());

// Un clic en el fondo oscuro también cierra el detalle
detalle.addEventListener('click', (evento) => {
    if (evento.target === detalle) detalle.close();
});

// Al volver con el botón Atrás, el navegador puede restaurar la página
// desde su memoria: se vuelve a comprobar la sesión
window.addEventListener('pageshow', (evento) => {
    if (evento.persisted) window.location.reload();
});

cargarSesion();
