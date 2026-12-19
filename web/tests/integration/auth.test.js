const {
    test,
    before,
    after,
    beforeEach,
    afterEach,
    mock: testMock
} = require('node:test');

const assert = require('node:assert/strict');

// Configuración ficticia exclusiva para las pruebas
process.env.API_URL = 'https://utpl.test/login';
process.env.AUTH_TOKEN = 'token-de-prueba';
process.env.NODE_ENV = 'test';
process.env.VERCEL = '0';

// Bloqueo adicional de operaciones reales en PostgreSQL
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
    hashSessionToken
} = require('../../src/utils/token');

const {
    SESSION_COOKIE_NAME
} = require('../../src/config/session');

const app = require('../../src/app');

// Conservar fetch para las peticiones locales
const localFetch = globalThis.fetch;

let server;
let baseUrl;

// Control de operaciones de usuarios
let persistenceCalls = [];
let expectedPersistenceCalls = 0;
let saveBehavior;

// Control de operaciones de sesiones
let sessionCalls = [];
let expectedSessionCalls = 0;
let sessionBehavior;

const credentials = {
    username: 'estudiante',
    password: 'prueba123'
};

// ==================================================
// CONFIGURACION DE PRUEBAS
// ==================================================

beforeEach(() => {

    persistenceCalls = [];
    expectedPersistenceCalls = 0;

    saveBehavior = async () => {

        throw new Error('UNEXPECTED_DATABASE_ACCESS');
    };

    sessionCalls = [];
    expectedSessionCalls = 0;

    sessionBehavior = async () => {

        throw new Error('UNEXPECTED_SESSION_CREATION');
    };
});

afterEach(() => {

    assert.equal(
        persistenceCalls.length,
        expectedPersistenceCalls,
        'Cantidad incorrecta de operaciones de usuarios'
    );

    assert.equal(
        sessionCalls.length,
        expectedSessionCalls,
        'Cantidad incorrecta de operaciones de sesiones'
    );

    assert.equal(
        unexpectedDatabaseCalls,
        0,
        'Una prueba intento consultar PostgreSQL real'
    );
});

before(async () => {

    // Simular persistencia de usuarios.
    testMock.method(
        usuariosRepository,
        'upsertUsuario',
        async (usuario) => {

            persistenceCalls.push(usuario);

            return saveBehavior(usuario);
        }
    );

    // Simular persistencia de sesiones
    testMock.method(
        sesionesRepository,
        'createSession',
        async (tokenHash, idUsuario) => {

            sessionCalls.push({
                tokenHash,
                idUsuario
            });

            return sessionBehavior(
                tokenHash,
                idUsuario
            );
        }
    );

    // Iniciar un servidor independiente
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

function mockUtpl(t, data, status = 200) {

    return t.mock.method(
        globalThis,
        'fetch',
        async () => {

            return new Response(
                JSON.stringify(data),
                {
                    status,
                    headers: {
                        'Content-Type': 'application/json',
                        'X-CSRF-Protection': '1'
                    }
                }
            );
        }
    );
}

function postLogin(body) {

    return localFetch(
        `${baseUrl}/api/login-proxy`,
        {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'X-CSRF-Protection': '1'
            },
            body
        }
    );
}

function createInstitutionalUser() {

    return {
        id: 100,
        username: 'estudiante',
        identification: '1234567890',
        firstName: 'Estudiante',
        lastName: 'Prueba',
        genere: 'M',
        role: {
            code: 'estudiante'
        },
        type: 'utpl',
        active: true,
        permissions: [
            { code: 'TEST_PERMISSION' }
        ]
    };
}

// ==================================================
// PRUEBA 1: AUTENTICACION EXITOSA
// ==================================================

test(
    'Permite autenticacion institucional exitosa y persiste al usuario',
    async (t) => {

        expectedPersistenceCalls = 1;
        expectedSessionCalls = 1;

        // Simular un usuario registrado correctamente.
        saveBehavior = async (usuario) => ({

            id_usuario: 1,
            username: usuario.username,
            rol: usuario.rol
        });

        const expiresAt = new Date(
            '2030-01-01T08:00:00Z'
        );

        // Simular una sesión creada correctamente.
        sessionBehavior = async (
            tokenHash,
            idUsuario
        ) => ({

            id_usuario: idUsuario,
            expira_en: expiresAt
        });

        const mock = mockUtpl(
            t,
            createInstitutionalUser()
        );

        const response = await postLogin(
            JSON.stringify(credentials)
        );

        assert.equal(response.status, 200);

        assert.equal(
            response.headers.get('cache-control'),
            'no-store'
        );

        // Verificar la cookie de autenticación.
        const cookie = response.headers.get('set-cookie');

        assert.ok(cookie);

        assert.ok(
            cookie.startsWith(`${SESSION_COOKIE_NAME}=`)
        );

        assert.match(cookie, /;\s*HttpOnly\b/i);

        assert.match(cookie, /;\s*SameSite=Lax\b/i);

        assert.match(cookie, /;\s*Path=\//i);

        // En pruebas utilizamos HTTP local.
        assert.doesNotMatch(cookie, /;\s*Secure\b/i);

        assert.doesNotMatch(cookie, /;\s*Domain=/i);

        assert.ok(
            cookie.includes(
                `Expires=${expiresAt.toUTCString()}`
            )
        );

        // Extraer el token ficticio.
        const token = cookie
            .split(';')[0]
            .slice(SESSION_COOKIE_NAME.length + 1);

        assert.match(token, /^[0-9a-f]{64}$/);

        // Verificar que solo se almacena su hash.
        assert.deepEqual(sessionCalls[0], {
            tokenHash: hashSessionToken(token),
            idUsuario: 1
        });

        // Verificar la respuesta pública.
        assert.deepEqual(await response.json(), {

            firstName: 'Estudiante',

            lastName: 'Prueba',

            role: {
                code: 'estudiante'
            },

            permissions: [
                { code: 'TEST_PERMISSION' }
            ]
        });

        // Verificar los datos enviados al repositorio.
        assert.deepEqual(persistenceCalls[0], {

            username: 'estudiante',
            identificacion: '1234567890',
            nombres: 'Estudiante',
            apellidos: 'Prueba',
            genero: 'M',
            rol: 'estudiante',
            tipo_cuenta: 'utpl'
        });

        // Verificar la comunicación con la API UTPL.
        assert.equal(mock.mock.calls.length, 1);

        const [url, options] =
            mock.mock.calls[0].arguments;

        assert.equal(url, process.env.API_URL);

        assert.equal(options.method, 'POST');

        assert.equal(
            options.headers.Authorization,
            process.env.AUTH_TOKEN
        );

        assert.deepEqual(
            JSON.parse(options.body),
            credentials
        );
    }
);

// ==================================================
// PRUEBA 2: CREDENCIALES INCORRECTAS
// ==================================================

test('Rechaza credenciales incorrectas', async (t) => {

    mockUtpl(t, {
        errorMessage: 'Credenciales incorrectas'
    }, 401);

    const response = await postLogin(
        JSON.stringify(credentials)
    );

    assert.equal(response.status, 401);

    assert.equal(
        response.headers.has('set-cookie'),
        false
    );

    await response.arrayBuffer();
});

// ==================================================
// PRUEBA 3: RESPUESTA INSTITUCIONAL INVALIDA
// ==================================================

test('Rechaza una respuesta institucional vacia', async (t) => {

    mockUtpl(t, {}, 200);

    const response = await postLogin(
        JSON.stringify(credentials)
    );

    assert.equal(response.status, 502);

    assert.equal(
        response.headers.has('set-cookie'),
        false
    );

    await response.arrayBuffer();
});

// ==================================================
// PRUEBA 4: SERVICIO NO DISPONIBLE
// ==================================================

test('Controla la indisponibilidad de la API UTPL', async (t) => {

    mockUtpl(t, {}, 503);

    const response = await postLogin(
        JSON.stringify(credentials)
    );

    assert.equal(response.status, 503);

    assert.equal(
        response.headers.has('set-cookie'),
        false
    );

    await response.arrayBuffer();
});

// ==================================================
// PRUEBA 5: TIEMPO DE ESPERA EXCEDIDO
// ==================================================

test('Controla el timeout de la API UTPL', async (t) => {

    t.mock.method(globalThis, 'fetch', async () => {

        throw new DOMException(
            'Tiempo de espera excedido',
            'TimeoutError'
        );
    });

    const response = await postLogin(
        JSON.stringify(credentials)
    );

    assert.equal(response.status, 504);

    assert.equal(
        response.headers.has('set-cookie'),
        false
    );

    await response.arrayBuffer();
});

// ==================================================
// PRUEBA 6: DATOS INVALIDOS
// ==================================================

test('Rechaza datos invalidos sin consultar UTPL', async (t) => {

    const mock = mockUtpl(t, {});

    const response = await postLogin('{}');

    assert.equal(response.status, 400);

    assert.equal(mock.mock.calls.length, 0);

    await response.arrayBuffer();
});

// ==================================================
// PRUEBA 7: JSON MALFORMADO
// ==================================================

test('Rechaza peticiones con JSON malformado', async (t) => {

    const mock = mockUtpl(t, {});

    const response = await postLogin('{');

    assert.equal(response.status, 400);

    assert.equal(mock.mock.calls.length, 0);

    assert.deepEqual(await response.json(), {
        errorMessage:
            'El formato JSON de la petición es inválido.'
    });
});

// ==================================================
// PRUEBA 8: PETICION DEMASIADO GRANDE
// ==================================================

test('Rechaza peticiones superiores a 10 KB', async (t) => {

    const mock = mockUtpl(t, {});

    const response = await postLogin(
        JSON.stringify({
            username: 'estudiante',
            password: 'a'.repeat(15000)
        })
    );

    assert.equal(response.status, 413);

    assert.equal(mock.mock.calls.length, 0);

    await response.arrayBuffer();
});

// ==================================================
// PRUEBA 9: RUTA INEXISTENTE
// ==================================================

test('Devuelve JSON para rutas API inexistentes', async (t) => {

    const mock = mockUtpl(t, {});

    const response = await localFetch(
        `${baseUrl}/api/inexistente`
    );

    assert.equal(response.status, 404);

    assert.equal(mock.mock.calls.length, 0);

    assert.deepEqual(await response.json(), {

        errorMessage:
            'El recurso solicitado no existe.'
    });
});

// ==================================================
// PRUEBA 10: CUENTA INACTIVA
// ==================================================

test('Rechaza cuentas institucionales inactivas', async (t) => {

    const data = createInstitutionalUser();

    data.active = false;

    mockUtpl(t, data);

    const response = await postLogin(
        JSON.stringify(credentials)
    );

    assert.equal(response.status, 403);

    assert.equal(
        response.headers.has('set-cookie'),
        false
    );

    await response.arrayBuffer();
});

// ==================================================
// PRUEBA 11: ESTADO INSTITUCIONAL INVALIDO
// ==================================================

test('Rechaza respuestas sin estado de activacion', async (t) => {

    const data = createInstitutionalUser();

    delete data.active;

    mockUtpl(t, data);

    const response = await postLogin(
        JSON.stringify(credentials)
    );

    assert.equal(response.status, 502);

    assert.equal(
        response.headers.has('set-cookie'),
        false
    );

    await response.arrayBuffer();
});

// ==================================================
// PRUEBA 12: CONFLICTO DE IDENTIDAD
// ==================================================

test('Rechaza conflictos de identidad durante el login', async (t) => {

    expectedPersistenceCalls = 1;

    mockUtpl(t, createInstitutionalUser());

    saveBehavior = async () => {

        const error = new Error(
            'Conflicto de identidad'
        );

        error.code = 'USER_IDENTITY_CONFLICT';

        throw error;
    };

    const response = await postLogin(
        JSON.stringify(credentials)
    );

    assert.equal(response.status, 409);

    assert.equal(
        response.headers.has('set-cookie'),
        false
    );

    await response.arrayBuffer();
});

// ==================================================
// PRUEBA 13: BASE DE DATOS NO DISPONIBLE
// ==================================================

test('Controla errores de persistencia durante el login', async (t) => {

    expectedPersistenceCalls = 1;

    mockUtpl(t, createInstitutionalUser());

    saveBehavior = async () => {

        const error = new Error(
            'Conexion no disponible'
        );

        error.code = 'ECONNREFUSED';

        throw error;
    };

    const response = await postLogin(
        JSON.stringify(credentials)
    );

    assert.equal(response.status, 503);

    assert.deepEqual(await response.json(), {

        errorMessage:
            'El servicio de registro no está disponible temporalmente.'
    });

    assert.equal(
        response.headers.has('set-cookie'),
        false
    );
});
