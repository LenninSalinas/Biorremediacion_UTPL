const {
    test,
    before,
    after,
    beforeEach,
    afterEach,
    mock: testMock
} = require('node:test');

const assert = require('node:assert/strict');

const usuariosRepository = require(
    '../../src/repositories/usuarios.repository'
);

// Configuración ficticia exclusiva para las pruebas
process.env.API_URL = 'https://utpl.test/login';
process.env.AUTH_TOKEN = 'token-de-prueba';

const app = require('../../src/app');

// Conservar fetch para las peticiones locales
const localFetch = globalThis.fetch;

let server;
let baseUrl;

let persistenceCalls = [];
let expectedPersistenceCalls = 0;
let saveBehavior;

const credentials = {
    username: 'estudiante',
    password: 'prueba123'
};

// Reiniciar la simulación antes de cada prueba
beforeEach(() => {

    persistenceCalls = [];
    expectedPersistenceCalls = 0;

    saveBehavior = async () => {
        throw new Error('UNEXPECTED_DATABASE_ACCESS');
    };
});

// Verificar la cantidad de operaciones de persistencia.
afterEach(() => {

    assert.equal(
        persistenceCalls.length,
        expectedPersistenceCalls
    );
});

// Iniciar un servidor independiente para las pruebas
before(async () => {

    // Impedir que las pruebas consulten PostgreSQL real
    testMock.method(
        usuariosRepository,
        'upsertUsuario',
        async (usuario) => {
            persistenceCalls.push(usuario);
            return saveBehavior(usuario);
        }
    );

    await new Promise((resolve, reject) => {
        server = app.listen(0, '127.0.0.1', resolve);
        server.once('error', reject);
    });
    baseUrl = `http://127.0.0.1:${server.address().port}`;
});

// Cerrar el servidor al terminar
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

// Simular las respuestas de la API institucional
function mockUtpl(t, data, status = 200) {
    return t.mock.method(globalThis, 'fetch', async () => {
        return new Response(JSON.stringify(data), {
            status,
            headers: {
                'Content-Type': 'application/json'
            }
        });
    });
}

// Enviar peticiones al servidor de pruebas
function postLogin(body) {
    return localFetch(`${baseUrl}/api/login-proxy`, {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json'
        },
        body
    });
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
// PRUEBA 1: AUTENTICACIÓN EXITOSA
// ==================================================
test(
    'Permite autenticacion institucional exitosa y persiste al usuario',
    async (t) => {

        expectedPersistenceCalls = 1;

        saveBehavior = async (usuario) => ({
            id_usuario: 1,
            username: usuario.username,
            rol: usuario.rol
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
});

// ==================================================
// PRUEBA 6: DATOS INVALIDOS
// ==================================================

test('Rechaza datos invalidos sin consultar UTPL', async (t) => {

    const mock = mockUtpl(t, {});

    const response = await postLogin('{}');

    assert.equal(response.status, 400);
    assert.equal(mock.mock.calls.length, 0);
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

    const response = await postLogin(JSON.stringify({
        username: 'estudiante',
        password: 'a'.repeat(15000)
    }));

    assert.equal(response.status, 413);
    assert.equal(mock.mock.calls.length, 0);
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
        errorMessage: 'El recurso solicitado no existe.'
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
});

// ==================================================
// PRUEBA 12: CONFLICTO DE IDENTIDAD
// ==================================================

test('Rechaza conflictos de identidad durante el login', async (t) => {

    expectedPersistenceCalls = 1;

    mockUtpl(t, createInstitutionalUser());

    saveBehavior = async () => {

        const error = new Error('Conflicto de identidad');

        error.code = 'USER_IDENTITY_CONFLICT';

        throw error;
    };

    const response = await postLogin(
        JSON.stringify(credentials)
    );

    assert.equal(response.status, 409);
});

// ==================================================
// PRUEBA 13: BASE DE DATOS NO DISPONIBLE
// ==================================================

test('Controla errores de persistencia durante el login', async (t) => {

    expectedPersistenceCalls = 1;

    mockUtpl(t, createInstitutionalUser());

    saveBehavior = async () => {

        const error = new Error('Conexion no disponible');

        error.code = 'ECONNREFUSED';

        throw error;
    };

    const response = await postLogin(
        JSON.stringify(credentials)
    );

    assert.equal(response.status, 503);
});
