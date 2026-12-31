const { test, before, after, beforeEach, mock } = require('node:test');
const assert = require('node:assert/strict');
const { Pool } = require('pg');

// Configuracion ficticia
process.env.NODE_ENV = 'test';
process.env.VERCEL = '0';
process.env.API_URL = 'https://utpl.test/login';
process.env.AUTH_TOKEN = 'token-de-prueba';

// Impedir conexiones reales a PostgreSQL
function blockRealDatabase() {
    throw new Error('Conexion real no permitida.');
}

mock.method(Pool.prototype, 'query', blockRealDatabase);
mock.method(Pool.prototype, 'connect', blockRealDatabase);

const sesiones = require('../../src/repositories/sesiones.repository');
const docente = require('../../src/repositories/docente.repository');
const { SESSION_COOKIE_NAME } = require('../../src/config/session');

const FILTROS = { desde: '2026-12-01', hasta: '2026-12-30' };
const COOKIE = `${SESSION_COOKIE_NAME}=${'a'.repeat(64)}`;

let rol;
let falla;
let estudiante;
let consultas;

mock.method(sesiones, 'validateAndTouchSession', async () => ({
    id_usuario: 1, username: 'x', nombres: 'X', apellidos: 'Y',
    rol, expira_en: new Date()
}));

function simular(nombre, resultado) {
    mock.method(docente, nombre, async (...args) => {
        consultas.push([nombre, ...args]);
        if (falla) throw new Error('detalle interno');
        return resultado();
    });
}

simular('getResumen', () => ({
    estudiantes: 1, practicas: 2, terminadas: 1,
    interrumpidas: 1, en_curso: 0, duracion_promedio: 90
}));
simular('getSerie', () => [
    { fecha: '2026-12-01', terminadas: 1, interrumpidas: 1, en_curso: 0 }
]);
simular('getEstudiantes', () => [{
    id_usuario: 5, username: 'mvega', nombres: 'MATEO', apellidos: null,
    practicas: 2, terminadas: 1, tiempo_total: 180,
    ultima_practica: new Date()
}]);
simular('getEstudiante', () => estudiante);
simular('getPracticasEstudiante', () => []);

const app = require('../../src/app');

let server;
let base;

before(async () => {
    mock.method(console, 'error', () => {});
    server = app.listen(0, '127.0.0.1');
    await new Promise(resolve => server.once('listening', resolve));
    base = `http://127.0.0.1:${server.address().port}/api/docente`;
});

after(() => new Promise(resolve => server.close(resolve)));

beforeEach(() => {
    rol = 'docente';
    falla = false;
    consultas = [];
    estudiante = {
        id_usuario: 5, username: 'mvega', identificacion: '1100000000',
        nombres: 'MATEO', apellidos: 'VEGA'
    };
});

function post(ruta, body, headers = {}) {
    return fetch(base + ruta, {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'X-CSRF-Protection': '1',
            Cookie: COOKIE,
            ...headers
        },
        body: JSON.stringify(body)
    });
}

test('Impide el acceso de estudiantes al panel docente', async () => {
    rol = 'estudiante';

    assert.equal((await post('/practicas', FILTROS)).status, 403);
    assert.equal((await post('/estudiantes/5', FILTROS)).status, 403);
    assert.deepEqual(consultas, []);
});

test('Rechaza consultas docentes sin sesion', async () => {
    assert.equal(
        (await post('/practicas', FILTROS, { Cookie: '' })).status,
        401
    );
});

test('Devuelve las practicas sin exponer la cedula', async () => {
    const res = await post('/practicas', FILTROS);
    const data = await res.json();

    assert.equal(res.status, 200);
    assert.equal(data.resumen.practicas, 2);
    assert.equal(data.estudiantes[0].correo, 'mvega@utpl.edu.ec');
    assert.equal(data.estudiantes[0].apellidos, '');
    assert.equal('cedula' in data.estudiantes[0], false);
});

test('Normaliza la busqueda y elige la agrupacion', async () => {
    await post('/practicas', {
        desde: '2026-01-01',
        hasta: '2026-12-30',
        buscar: '  SÁNCHEZ jperez@utpl.edu.ec ',
        estado: 'terminada',
        pagina: 2
    });

    assert.deepEqual(consultas[0][1], {
        desde: '2026-01-01',
        hasta: '2026-12-30',
        palabras: ['sanchez', 'jperez'],
        estado: 'terminada',
        pagina: 2,
        agrupacion: 'month'
    });
});

test('Rechaza filtros invalidos', async () => {
    const invalidos = [
        {},
        { ...FILTROS, desde: '2026-02-31' },
        { ...FILTROS, desde: '2026-12-31' },
        { ...FILTROS, desde: '2020-01-01' },
        { ...FILTROS, estado: 'otra' },
        { ...FILTROS, pagina: 0 },
        { ...FILTROS, buscar: 'x'.repeat(101) }
    ];

    for (const filtros of invalidos) {
        assert.equal((await post('/practicas', filtros)).status, 400);
    }

    assert.deepEqual(consultas, []);
});

test('Devuelve el detalle de un estudiante', async () => {
    const res = await post('/estudiantes/5', FILTROS);

    assert.equal(res.status, 200);
    assert.equal((await res.json()).cedula, '1100000000');

    estudiante = null;

    assert.equal((await post('/estudiantes/5', FILTROS)).status, 404);
    assert.equal((await post('/estudiantes/abc', FILTROS)).status, 404);
});

test('No expone detalles si falla la consulta docente', async () => {
    falla = true;

    const res = await post('/practicas', FILTROS);

    assert.equal(res.status, 503);
    assert.doesNotMatch(await res.text(), /detalle interno/);
});
