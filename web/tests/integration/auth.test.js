
const { test, before, after } = require('node:test');
const assert = require('node:assert/strict');

// Configuración ficticia exclusiva para las pruebas
process.env.API_URL = 'https://utpl.test/login';
process.env.AUTH_TOKEN = 'token-de-prueba';

const app = require('../../src/app');

// Conservar fetch para las peticiones locales
const localFetch = globalThis.fetch;

let server;
let baseUrl;

const credentials = {
    username: 'estudiante',
    password: 'prueba123'
};

// Iniciar un servidor independiente para las pruebas
before(async () => {
    await new Promise((resolve, reject) => {
        server = app.listen(0, '127.0.0.1', resolve);
        server.once('error', reject);
    });

    baseUrl = `http://127.0.0.1:${server.address().port}`;
});

// Cerrar el servidor al terminar
after(async () => {
    if (server) {
        await new Promise((resolve, reject) => {
            server.close(error => {
                if (error) reject(error);
                else resolve();
            });
        });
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

// ==================================================
// PRUEBA 1: AUTENTICACIÓN EXITOSA
// ==================================================

test('Permite autenticacion institucional exitosa', async (t) => {

    const mock = mockUtpl(t, {
        firstName: 'Estudiante',
        lastName: 'Prueba',
        role: { code: 'TEST' },
        permissions: [{ code: 'TEST_PERMISSION' }]
    });

    const response = await postLogin(
        JSON.stringify(credentials)
    );

    assert.equal(response.status, 200);
    assert.equal(
        response.headers.get('cache-control'),
        'no-store'
    );

    assert.deepEqual(await response.json(), {
        firstName: 'Estudiante',
        lastName: 'Prueba',
        role: { code: 'TEST' },
        permissions: [{ code: 'TEST_PERMISSION' }]
    });

    assert.equal(mock.mock.calls.length, 1);

    const [url, options] = mock.mock.calls[0].arguments;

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
});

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
