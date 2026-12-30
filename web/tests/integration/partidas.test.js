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
const partidas = require('../../src/repositories/partidas.repository');
const { SESSION_COOKIE_NAME } = require('../../src/config/session');

const COOKIE = `${SESSION_COOKIE_NAME}=${'a'.repeat(64)}`;

const PARTIDA = {
    id_sesion: 7,
    hora_inicio: new Date('2026-12-30T16:00:00Z'),
    hora_fin: new Date('2026-12-30T16:20:00Z')
};

let sesionValida;
let respuesta;
let llamadas;

mock.method(sesiones, 'validateAndTouchSession', async () =>
    sesionValida
        ? { id_usuario: 3, username: 'x', nombres: 'X', apellidos: 'Y',
            rol: 'estudiante', expira_en: new Date() }
        : null
);

for (const nombre of ['createPartida', 'touchPartida', 'finishPartida']) {
    mock.method(partidas, nombre, async (...args) => {
        llamadas.push([nombre, ...args]);
        if (respuesta instanceof Error) throw respuesta;
        return respuesta;
    });
}

const app = require('../../src/app');

let server;
let base;

before(async () => {
    mock.method(console, 'error', () => {});
    server = app.listen(0, '127.0.0.1');
    await new Promise(resolve => server.once('listening', resolve));
    base = `http://127.0.0.1:${server.address().port}/api/partidas`;
});

after(() => new Promise(resolve => server.close(resolve)));

beforeEach(() => {
    sesionValida = true;
    respuesta = PARTIDA;
    llamadas = [];
});

function post(ruta = '', body = {}, headers = {}) {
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

test('Inicia una partida para el usuario de la sesion', async () => {
    const res = await post('', { idUsuario: 99 });

    assert.equal(res.status, 201);
    assert.equal((await res.json()).id, 7);
    assert.deepEqual(llamadas, [['createPartida', 3]]);
});

test('Registra la actividad y el final de la partida', async () => {
    assert.equal((await post('/7/actividad')).status, 200);
    assert.equal(
        (await post('/7/finalizar', { estado: 'terminada' })).status,
        200
    );
    assert.deepEqual(llamadas, [
        ['touchPartida', 7, 3],
        ['finishPartida', 7, 3, 'terminada']
    ]);
});

test('Rechaza peticiones sin sesion o sin proteccion CSRF', async () => {
    assert.equal(
        (await post('', {}, { 'X-CSRF-Protection': '0' })).status,
        403
    );

    sesionValida = false;

    assert.equal((await post()).status, 401);
    assert.deepEqual(llamadas, []);
});

test('Rechaza identificadores y estados invalidos', async () => {
    for (const id of ['0', 'abc', '-1', '2147483648']) {
        assert.equal((await post(`/${id}/actividad`)).status, 404);
    }

    assert.equal(
        (await post('/7/finalizar', { estado: 'en_curso' })).status,
        400
    );
    assert.deepEqual(llamadas, []);
});

test('Responde 404 si la partida es ajena o ya termino', async () => {
    respuesta = null;

    assert.equal((await post('/7/actividad')).status, 404);
    assert.equal(
        (await post('/7/finalizar', { estado: 'terminada' })).status,
        404
    );
});

test('Responde 503 si falla la base de datos', async () => {
    respuesta = new Error('detalle interno');

    const res = await post();

    assert.equal(res.status, 503);
    assert.doesNotMatch(await res.text(), /detalle interno/);
});
