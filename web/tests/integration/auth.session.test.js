const {
    test,
    before,
    after,
    afterEach,
    mock: testMock
} = require('node:test');

const assert = require('node:assert/strict');

// Simular el entorno de producción
process.env.NODE_ENV = 'production';
process.env.VERCEL = '0';

// Credenciales ficticias para la integración institucional
process.env.API_URL = 'https://utpl.test/login';
process.env.AUTH_TOKEN = 'token-de-prueba';

// Bloquear accesos reales a PostgreSQL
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

// Importar los repositorios
const usuariosRepository = require(
    '../../src/repositories/usuarios.repository'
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

const localFetch = globalThis.fetch;

let server;
let baseUrl;

const expiresAt = new Date(
    '2030-01-01T08:00:00Z'
);

const credentials = {
    username: 'prueba.cookie',
    password: 'prueba123'
};

// ==================================================
// CONFIGURACION DEL SERVIDOR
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

function mockLogin(t, sessionError = null) {

    // Simular respuesta de la API institucional.
    t.mock.method(
        globalThis,
        'fetch',
        async () => {

            return new Response(
                JSON.stringify({
                    id: 100,
                    username: 'prueba.cookie',
                    identification: null,
                    firstName: 'Usuario',
                    lastName: 'Prueba',
                    genere: null,
                    active: true,
                    type: 'utpl',
                    role: {
                        code: 'estudiante'
                    },
                    permissions: []
                }),
                {
                    status: 200,
                    headers: {
                        'Content-Type': 'application/json'
                    }
                }
            );
        }
    );

    // Simular la persistencia del usuario
    const userMock = t.mock.method(
        usuariosRepository,
        'upsertUsuario',
        async (usuario) => ({

            id_usuario: 1,
            username: usuario.username,
            rol: usuario.rol
        })
    );

    // Simular la creación de sesión
    const sessionMock = t.mock.method(
        sesionesRepository,
        'createSession',
        async (tokenHash, idUsuario) => {

            if (sessionError) {

                throw sessionError;
            }

            return {
                id_usuario: idUsuario,
                expira_en: expiresAt
            };
        }
    );

    return {
        userMock,
        sessionMock
    };
}

function postLogin() {

    return localFetch(
        `${baseUrl}/api/login-proxy`,
        {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'X-CSRF-Protection': '1'
            },
            body: JSON.stringify(credentials)
        }
    );
}

// ==================================================
// PRUEBA 1: COOKIE SEGURA EN PRODUCCION
// ==================================================

test('Entrega una cookie segura de autenticacion en produccion',
    async (t) => {

        const {
            userMock,
            sessionMock
        } = mockLogin(t);

        const response = await postLogin();

        assert.equal(response.status, 200);

        const cookie = response.headers.get('set-cookie');

        assert.ok(cookie);

        assert.ok(
            cookie.startsWith(
                `${SESSION_COOKIE_NAME}=`
            )
        );

        // En producción Secure es obligatorio.
        assert.match(cookie, /;\s*Secure\b/i);

        assert.match(cookie, /;\s*HttpOnly\b/i);

        assert.match(cookie, /;\s*SameSite=Lax\b/i);

        assert.match(cookie, /;\s*Path=\//i);

        assert.doesNotMatch(cookie, /;\s*Domain=/i);

        assert.ok(
            cookie.includes(
                `Expires=${expiresAt.toUTCString()}`
            )
        );

        assert.equal(
            response.headers.get('cache-control'),
            'no-store'
        );

        const token = cookie
            .split(';')[0]
            .slice(SESSION_COOKIE_NAME.length + 1);

        assert.match(
            token,
            /^[0-9a-f]{64}$/
        );

        // Verificar datos públicos
        const data = await response.json();

        assert.deepEqual(data, {

            firstName: 'Usuario',

            lastName: 'Prueba',

            role: {
                code: 'estudiante'
            },

            permissions: []
        });

        // El token no debe aparecer en el JSON
        assert.equal(
            Object.hasOwn(data, 'token'),
            false
        );

        assert.equal(
            Object.hasOwn(data, 'session'),
            false
        );

        assert.equal(
            Object.hasOwn(data, 'tokenHash'),
            false
        );

        // Verificar la persistencia simulada
        assert.equal(userMock.mock.calls.length, 1);

        assert.equal(sessionMock.mock.calls.length, 1);

        assert.deepEqual(
            sessionMock.mock.calls[0].arguments,
            [
                hashSessionToken(token),
                1
            ]
        );
    }
);

// ==================================================
// PRUEBA 2: ERROR AL CREAR UNA SESION
// ==================================================

test('No autentica al usuario si falla la creacion de la sesion',
    async (t) => {

        const error = Object.assign(
            new Error('Conexion no disponible'),
            {
                code: 'ECONNREFUSED'
            }
        );

        const {
            userMock,
            sessionMock
        } = mockLogin(t, error);

        const response = await postLogin();

        assert.equal(response.status, 503);

        // No debe entregarse una cookie de sesión.
        assert.equal(
            response.headers.has('set-cookie'),
            false
        );

        assert.deepEqual(await response.json(), {

            errorMessage:
                'No se pudo iniciar la sesión.'
        });

        assert.equal(
            userMock.mock.calls.length,
            1
        );

        assert.equal(
            sessionMock.mock.calls.length,
            1
        );
    }
);
