
const { test, before, after } = require('node:test');
const assert = require('node:assert/strict');

// Configuración ficticia para las pruebas
process.env.API_URL = 'https://utpl.test/login';
process.env.AUTH_TOKEN = 'token-de-prueba';
process.env.VERCEL = '0';

const app = require('../../src/app');

const localFetch = globalThis.fetch;

let server;
let baseUrl;
let externalCalls = 0;

// Iniciar un servidor independiente
before(async () => {

    // Impedir peticiones reales a la API institucional
    globalThis.fetch = async () => {
        externalCalls++;

        throw new Error(
            'Las peticiones externas no están permitidas en esta prueba.'
        );
    };

    await new Promise((resolve, reject) => {
        server = app.listen(0, '127.0.0.1', resolve);
        server.once('error', reject);
    });

    baseUrl = `http://127.0.0.1:${server.address().port}`;
});

// Cerrar el servidor al finalizar
after(async () => {

    globalThis.fetch = localFetch;

    if (server) {
        await new Promise((resolve, reject) => {
            server.close(error => {
                if (error) reject(error);
                else resolve();
            });
        });
    }

    assert.equal(externalCalls, 0);
});

// ==================================================
// PRUEBA 1: CABECERAS DE SEGURIDAD
// ==================================================

test('Aplica las cabeceras de seguridad HTTP', async () => {

    const response = await localFetch(baseUrl);

    assert.equal(response.status, 200);

    assert.equal(
        response.headers.get('x-content-type-options'),
        'nosniff'
    );

    assert.equal(
        response.headers.get('x-frame-options'),
        'DENY'
    );

    assert.equal(
        response.headers.get('referrer-policy'),
        'strict-origin-when-cross-origin'
    );

    assert.equal(
        response.headers.has('x-powered-by'),
        false
    );

    await response.arrayBuffer();
});

// ==================================================
// PRUEBA 2: PROTECCION DE VARIABLES DE ENTORNO
// ==================================================

test('Impide el acceso publico al archivo .env', async () => {

    const response = await localFetch(
        `${baseUrl}/.env`
    );

    assert.equal(response.status, 404);

    await response.arrayBuffer();
});

// ==================================================
// PRUEBA 3: PROTECCION DE ARCHIVOS INTERNOS
// ==================================================

test('Impide el acceso publico a archivos internos', async () => {

    const privatePaths = [
        '/server.js',
        '/package.json',
        '/package-lock.json',
        '/src/app.js',
        '/src/config/env.js',
        '/src/integrations/utpl.client.js',
        '/Dockerfile',
        '/compose.yaml',
        '/compose.dev.yaml'
    ];

    for (const file of privatePaths) {

        const response = await localFetch(
            `${baseUrl}${file}`
        );

        assert.equal(
            response.status,
            404,
            `El archivo ${file} no debe ser publico`
        );

        await response.arrayBuffer();
    }
});

// ==================================================
// PRUEBA 4: RECHAZA INICIO DE SESION SIN PROTECCIÓN
// ==================================================
test('Rechaza el inicio de sesion sin proteccion CSRF', async () => {

    const response = await localFetch(
        `${baseUrl}/api/login-proxy`,
        {
            method: 'POST',

            headers: {
                'Content-Type': 'application/json'
            },

            body: JSON.stringify({
                username: 'estudiante',
                password: 'prueba123'
            })
        }
    );

    assert.equal(response.status, 403);
    assert.equal(externalCalls, 0);

    await response.arrayBuffer();
});

// ==================================================
// PRUEBA 5: RECHAZA INTENTOS DE AUTENTICACIÓN DE OTROS SITIOS
// ==================================================
test('Rechaza intentos de autenticacion desde sitios externos', async () => {

    const response = await localFetch(
        `${baseUrl}/api/login-proxy`,
        {
            method: 'POST',

            headers: {
                'Content-Type': 'application/json',
                'X-CSRF-Protection': '1',
                'Sec-Fetch-Site': 'cross-site'
            },

            body: JSON.stringify({
                username: 'estudiante',
                password: 'prueba123'
            })
        }
    );

    assert.equal(response.status, 403);
    assert.equal(externalCalls, 0);

    await response.arrayBuffer();
});

// ==================================================
// PRUEBA 6: LIMITACION DE PETICIONES
// ==================================================

test('Limita peticiones e impide evadir el limite mediante IP falsa', async () => {

    function postLogin(extraHeaders = {}) {

        return localFetch(`${baseUrl}/api/login-proxy`, {
            method: 'POST',

            headers: {
                'Content-Type': 'application/json',
                'X-CSRF-Protection': '1',
                ...extraHeaders
            },

            body: '{}'
        });
    }

    // Las primeras diez peticiones llegan al validador
    for (let i = 0; i < 10; i++) {

        const response = await postLogin();

        assert.equal(response.status, 400);

        await response.arrayBuffer();
    }

    // La undécima petición debe ser bloqueada
    const blockedResponse = await postLogin();

    assert.equal(blockedResponse.status, 429);

    const retryAfter = blockedResponse.headers.get(
        'retry-after'
    );

    assert.ok(retryAfter !== null);
    assert.ok(Number.isInteger(Number(retryAfter)));
    assert.ok(Number(retryAfter) > 0);
    assert.ok(Number(retryAfter) <= 900);

    assert.equal(
        blockedResponse.headers.get('cache-control'),
        'no-store'
    );

    await blockedResponse.arrayBuffer();

    // Intentar evadir el límite mediante IP falsas
    const fakeIps = [
        '192.0.2.10',
        '198.51.100.20',
        '203.0.113.30'
    ];

    for (const ip of fakeIps) {

        const response = await postLogin({
            'X-Forwarded-For': ip
        });

        assert.equal(response.status, 429);

        await response.arrayBuffer();
    }
});
