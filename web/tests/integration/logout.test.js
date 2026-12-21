const {
    test,
    before,
    after,
    beforeEach,
    mock
} = require('node:test');

const assert = require('node:assert/strict');
const { Pool } = require('pg');

// Configuracion ficticia
process.env.NODE_ENV = 'test';
process.env.VERCEL = '0';
process.env.API_URL = 'https://utpl.test/login';
process.env.AUTH_TOKEN = 'token-de-prueba';

let databaseCalls = 0;

// Impedir conexiones reales a PostgreSQL
function blockRealDatabase() {

    databaseCalls++;

    throw new Error(
        'Las conexiones reales a PostgreSQL no estan permitidas.'
    );
}

mock.method(Pool.prototype, 'query', blockRealDatabase);
mock.method(Pool.prototype, 'connect', blockRealDatabase);

const repository = require('../../src/repositories/sesiones.repository');

const {
    SESSION_COOKIE_NAME
} = require('../../src/config/session');

const {
    hashSessionToken
} = require('../../src/utils/token');

const TOKEN = 'a'.repeat(64);
const TOKEN_HASH = hashSessionToken(TOKEN);

const COOKIE = `${SESSION_COOKIE_NAME}=${TOKEN}`;

let revoked = false;
let failRevoke = false;
let revokeCalls = [];

// Simular la revocacion de sesiones
mock.method(repository, 'revokeSession', async (hash) => {

    revokeCalls.push(hash);

    if (failRevoke) {
        throw new Error('PostgreSQL no disponible');
    }

    if (revoked || hash !== TOKEN_HASH) {
        return false;
    }

    revoked = true;

    return true;
});

// Simular la validacion de sesiones
mock.method(
    repository,
    'validateAndTouchSession',
    async (hash) => {

        if (revoked || hash !== TOKEN_HASH) {
            return null;
        }

        return {
            id_usuario: 1,
            username: 'estudiante.prueba',
            nombres: 'Estudiante',
            apellidos: 'Prueba',
            rol: 'estudiante',
            expira_en: new Date(Date.now() + 3600000)
        };
    }
);

const app = require('../../src/app');

let server;
let baseUrl;

before(async () => {

    await new Promise((resolve, reject) => {

        server = app.listen(0, '127.0.0.1', resolve);
        server.once('error', reject);
    });

    baseUrl = `http://127.0.0.1:${server.address().port}`;
});

beforeEach(() => {

    revoked = false;
    failRevoke = false;
    revokeCalls = [];
});

after(async () => {

    try {

        if (server) {

            await new Promise((resolve, reject) => {

                server.close(error => {

                    if (error) reject(error);
                    else resolve();
                });
            });
        }

        assert.equal(databaseCalls, 0);

    } finally {

        mock.restoreAll();
    }
});

// Funcion auxiliar para solicitar el cierre de sesion
function logout(headers = {}) {

    return fetch(`${baseUrl}/api/logout`, {
        method: 'POST',
        headers
    });
}

// ==================================================
// PRUEBA 1: PROTECCION CSRF
// ==================================================

test('Rechaza el cierre de sesion sin proteccion CSRF', async () => {

    const response = await logout({
        Cookie: COOKIE
    });

    assert.equal(response.status, 403);
    assert.equal(revokeCalls.length, 0);

    await response.arrayBuffer();
});

// ==================================================
// PRUEBA 2: PETICIONES DE OTRO ORIGEN
// ==================================================

test('Rechaza peticiones identificadas como cross-site', async () => {

    const response = await logout({
        Cookie: COOKIE,
        'X-CSRF-Protection': '1',
        'Sec-Fetch-Site': 'cross-site'
    });

    assert.equal(response.status, 403);
    assert.equal(revokeCalls.length, 0);

    await response.arrayBuffer();
});

// ==================================================
// PRUEBA 3: COMPROBACION DE CORS
// ==================================================

test('No autoriza solicitudes CORS externas para cerrar sesion', async () => {

    const response = await fetch(`${baseUrl}/api/logout`, {

        method: 'OPTIONS',

        headers: {
            Origin: 'https://externo.test',
            'Access-Control-Request-Method': 'POST',
            'Access-Control-Request-Headers': 'x-csrf-protection'
        }
    });

    assert.equal(
        response.headers.get('access-control-allow-origin'),
        null
    );

    assert.equal(
        response.headers.get('access-control-allow-headers'),
        null
    );

    assert.equal(revokeCalls.length, 0);

    await response.arrayBuffer();
});

// ==================================================
// PRUEBA 4: REVOCACION EXITOSA
// ==================================================

test('Revoca la sesion y elimina la cookie de autenticacion', async () => {

    // Comprobar que la sesion inicialmente funciona
    const sessionBefore = await fetch(`${baseUrl}/api/session`, {
        headers: {
            Cookie: COOKIE
        }
    });

    assert.equal(sessionBefore.status, 200);

    await sessionBefore.arrayBuffer();

    // Cerrar la sesion
    const response = await logout({
        Cookie: COOKIE,
        'X-CSRF-Protection': '1'
    });

    assert.equal(response.status, 204);

    assert.deepEqual(revokeCalls, [TOKEN_HASH]);

    assert.equal(revoked, true);

    const cookie = response.headers.get('set-cookie');

    assert.ok(cookie);

    assert.ok(
        cookie.startsWith(`${SESSION_COOKIE_NAME}=;`)
    );

    assert.match(cookie, /HttpOnly/i);
    assert.match(cookie, /SameSite=Lax/i);
    assert.match(cookie, /Path=\//i);

    assert.ok(
        Date.parse(cookie.match(/Expires=([^;]+)/i)[1]) < Date.now()
    );

    assert.equal(
        response.headers.get('cache-control'),
        'no-store'
    );

    // Intentar reutilizar la sesion revocada
    const sessionAfter = await fetch(`${baseUrl}/api/session`, {
        headers: {
            Cookie: COOKIE
        }
    });

    assert.equal(sessionAfter.status, 401);

    await sessionAfter.arrayBuffer();
});

// ==================================================
// PRUEBA 5: PETICION SIN COOKIE
// ==================================================

test('Permite cerrar sesion cuando no existe una cookie', async () => {

    const response = await logout({
        'X-CSRF-Protection': '1'
    });

    assert.equal(response.status, 204);
    assert.equal(revokeCalls.length, 0);
    assert.ok(response.headers.get('set-cookie'));
});

// ==================================================
// PRUEBA 6: COOKIE INVALIDA
// ==================================================

test('Elimina cookies invalidas sin consultar PostgreSQL', async () => {

    const response = await logout({
        Cookie: `${SESSION_COOKIE_NAME}=invalido`,
        'X-CSRF-Protection': '1'
    });

    assert.equal(response.status, 204);
    assert.equal(revokeCalls.length, 0);
    assert.ok(response.headers.get('set-cookie'));
});

// ==================================================
// PRUEBA 7: SESION YA REVOCADA
// ==================================================

test('Permite repetir el cierre de una sesion revocada', async () => {

    revoked = true;

    const response = await logout({
        Cookie: COOKIE,
        'X-CSRF-Protection': '1'
    });

    assert.equal(response.status, 204);
    assert.deepEqual(revokeCalls, [TOKEN_HASH]);
    assert.ok(response.headers.get('set-cookie'));
});

// ==================================================
// PRUEBA 8: ERROR DE POSTGRESQL
// ==================================================

test('No confirma el cierre si falla la revocacion', async () => {

    failRevoke = true;

    const response = await logout({
        Cookie: COOKIE,
        'X-CSRF-Protection': '1'
    });

    assert.equal(response.status, 503);

    assert.equal(revoked, false);

    assert.equal(
        response.headers.get('set-cookie'),
        null
    );

    await response.arrayBuffer();
});
