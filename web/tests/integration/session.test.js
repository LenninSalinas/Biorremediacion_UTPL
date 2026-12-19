const {
    test,
    before,
    after,
    afterEach,
    mock: testMock
} = require('node:test');

const assert = require('node:assert/strict');

// Configuración exclusiva de prueba
process.env.NODE_ENV = 'test';
process.env.VERCEL = '0';
process.env.API_URL = 'https://utpl.test/login';
process.env.AUTH_TOKEN = 'token-de-prueba';

// Bloquear conexiones reales a PostgreSQL
const { Pool } = require('pg');

let unexpectedDatabaseCalls = 0;

function blockRealDatabase() {

    unexpectedDatabaseCalls++;

    throw new Error('REAL_DATABASE_ACCESS_FORBIDDEN');
}

testMock.method(
    Pool.prototype,
    'query',
    blockRealDatabase
);

testMock.method(
    Pool.prototype,
    'connect',
    blockRealDatabase
);

const sesionesRepository = require(
    '../../src/repositories/sesiones.repository'
);

const {
    SESSION_COOKIE_NAME
} = require('../../src/config/session');

const {
    hashSessionToken
} = require('../../src/utils/token');

const app = require('../../src/app');

const token = 'a'.repeat(64);

const validCookie =
    `${SESSION_COOKIE_NAME}=${token}`;

const expiresAt = new Date(
    '2030-01-01T08:00:00Z'
);

let server;
let baseUrl;

// ==================================================
// CONFIGURACION
// ==================================================

before(async () => {

    await new Promise((resolve, reject) => {

        server = app.listen(
            0,
            '127.0.0.1',
            resolve
        );

        server.once('error', reject);
    });

    baseUrl =
        `http://127.0.0.1:${server.address().port}`;
});

afterEach(() => {

    assert.equal(
        unexpectedDatabaseCalls,
        0,
        'Una prueba intento consultar PostgreSQL real'
    );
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

    } finally {

        testMock.restoreAll();
    }
});

// ==================================================
// FUNCIONES AUXILIARES
// ==================================================

function getSession(cookie) {

    const headers = {};

    if (cookie) {

        headers.Cookie = cookie;
    }

    return fetch(
        `${baseUrl}/api/session`,
        {
            method: 'GET',
            headers
        }
    );
}

function createSessionProfile() {

    return {

        id_usuario: 4,

        username: 'estudiante',

        nombres: 'Estudiante',

        apellidos: 'Prueba',

        rol: 'estudiante',

        expira_en: expiresAt
    };
}

// ==================================================
// PRUEBA 1: PETICION SIN COOKIE
// ==================================================

test('Rechaza la consulta de sesion sin autenticacion',
    async (t) => {

        const mock = t.mock.method(
            sesionesRepository,
            'validateAndTouchSession',
            async () => null
        );

        const response = await getSession();

        assert.equal(response.status, 401);

        assert.equal(
            mock.mock.calls.length,
            0
        );

        assert.equal(
            response.headers.get('cache-control'),
            'no-store'
        );

        await response.arrayBuffer();
    }
);

// ==================================================
// PRUEBA 2: COOKIE INVALIDA
// ==================================================

test('Rechaza la consulta con una cookie invalida',
    async (t) => {

        const mock = t.mock.method(
            sesionesRepository,
            'validateAndTouchSession',
            async () => null
        );

        const response = await getSession(
            `${SESSION_COOKIE_NAME}=invalido`
        );

        assert.equal(response.status, 401);

        assert.equal(
            mock.mock.calls.length,
            0
        );

        await response.arrayBuffer();
    }
);

// ==================================================
// PRUEBA 3: SESION VALIDA
// ==================================================

test('Devuelve el perfil correspondiente a una sesion valida',
    async (t) => {

        const mock = t.mock.method(
            sesionesRepository,
            'validateAndTouchSession',
            async () => createSessionProfile()
        );

        const response = await getSession(
            validCookie
        );

        assert.equal(response.status, 200);

        assert.equal(
            response.headers.get('cache-control'),
            'no-store'
        );

        assert.deepEqual(await response.json(), {

            firstName: 'Estudiante',

            lastName: 'Prueba',

            role: {
                code: 'estudiante'
            },

            expiresAt: expiresAt.toISOString()
        });

        assert.equal(
            mock.mock.calls.length,
            1
        );

        assert.deepEqual(
            mock.mock.calls[0].arguments,
            [hashSessionToken(token)]
        );
    }
);

// ==================================================
// PRUEBA 4: SESION EXPIRADA O REVOCADA
// ==================================================

test('Rechaza la consulta de sesiones no vigentes',
    async (t) => {

        t.mock.method(
            sesionesRepository,
            'validateAndTouchSession',
            async () => null
        );

        const response = await getSession(
            validCookie
        );

        assert.equal(response.status, 401);

        assert.deepEqual(await response.json(), {

            errorMessage:
                'Sesion no valida o expirada.'
        });
    }
);

// ==================================================
// PRUEBA 5: ERROR DE BASE DE DATOS
// ==================================================

test('Controla la indisponibilidad del servicio de sesiones',
    async (t) => {

        t.mock.method(
            sesionesRepository,
            'validateAndTouchSession',
            async () => {

                throw new Error(
                    'Conexion no disponible'
                );
            }
        );

        const response = await getSession(
            validCookie
        );

        assert.equal(response.status, 503);

        assert.deepEqual(await response.json(), {

            errorMessage:
                'Servicio de autenticacion no disponible.'
        });
    }
);

// ==================================================
// PRUEBA 6: IGNORAR ROLES ENVIADOS POR EL CLIENTE
// ==================================================

test('Obtiene el rol desde la sesion y no desde la peticion',
    async (t) => {

        t.mock.method(
            sesionesRepository,
            'validateAndTouchSession',
            async () => createSessionProfile()
        );

        const response = await fetch(
            `${baseUrl}/api/session?role=docente&idUsuario=999`,
            {
                method: 'GET',
                headers: {
                    Cookie: validCookie,
                    'X-Role': 'docente'
                }
            }
        );

        assert.equal(response.status, 200);

        const data = await response.json();

        assert.equal(
            data.role.code,
            'estudiante'
        );

        assert.equal(
            Object.hasOwn(data, 'idUsuario'),
            false
        );
    }
);
