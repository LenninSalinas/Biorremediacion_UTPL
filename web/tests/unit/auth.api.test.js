const { test } = require('node:test');
const assert = require('node:assert/strict');

const modulePromise = import(
    '../../public/js/api/auth.api.mjs'
);

const PROFILE = {

    firstName: 'Estudiante',

    lastName: 'Prueba',

    role: {
        code: 'estudiante'
    }
};

// ==================================================
// PRUEBA 1: LOGIN EXITOSO
// ==================================================

test('Envia correctamente las credenciales de autenticacion', async () => {

    const { createAuthApi } = await modulePromise;

    const api = createAuthApi(async (url, options) => {

        assert.equal(url, '/api/login-proxy');
        assert.equal(options.method, 'POST');
        assert.equal(options.credentials, 'same-origin');
        assert.equal(options.cache, 'no-store');

        assert.equal(
            options.headers['X-CSRF-Protection'],
            '1'
        );

        assert.deepEqual(
            JSON.parse(options.body),
            {
                username: 'estudiante',
                password: 'prueba123'
            }
        );

        return Response.json(PROFILE);
    });

    const result = await api.login(
        'estudiante',
        'prueba123'
    );

    assert.equal(result.firstName, 'Estudiante');
    assert.equal(result.role.code, 'estudiante');
});

// ==================================================
// PRUEBA 2: CREDENCIALES INCORRECTAS
// ==================================================

test('Controla credenciales incorrectas', async () => {

    const {
        createAuthApi,
        AuthApiError
    } = await modulePromise;

    const api = createAuthApi(async () =>
        Response.json(
            { errorMessage: 'Credenciales incorrectas.' },
            { status: 401 }
        )
    );

    await assert.rejects(
        api.login('estudiante', 'incorrecta'),
        error =>
            error instanceof AuthApiError &&
            error.status === 401
    );
});

// ==================================================
// PRUEBA 3: LIMITACION DE PETICIONES
// ==================================================

test('Conserva el estado de limitacion de peticiones', async () => {

    const { createAuthApi } = await modulePromise;

    const api = createAuthApi(async () =>
        Response.json(
            { errorMessage: 'Demasiados intentos.' },
            { status: 429 }
        )
    );

    await assert.rejects(
        api.login('estudiante', 'prueba'),
        { status: 429 }
    );
});

// ==================================================
// PRUEBA 4: CONSULTA DE SESION
// ==================================================

test('Consulta correctamente una sesion autenticada', async () => {

    const { createAuthApi } = await modulePromise;

    const expiresAt = '2030-01-01T08:00:00.000Z';

    const api = createAuthApi(async (url, options) => {

        assert.equal(url, '/api/session');
        assert.equal(options.method, 'GET');
        assert.equal(options.credentials, 'same-origin');

        return Response.json({
            ...PROFILE,
            expiresAt
        });
    });

    const session = await api.getSession();

    assert.equal(session.role.code, 'estudiante');
    assert.equal(session.expiresAt, expiresAt);
});

// ==================================================
// PRUEBA 5: SESION INVALIDA
// ==================================================

test('Devuelve null cuando la sesion no es valida', async () => {

    const { createAuthApi } = await modulePromise;

    const api = createAuthApi(async () =>
        Response.json(
            { errorMessage: 'Sesion no valida.' },
            { status: 401 }
        )
    );

    assert.equal(await api.getSession(), null);
});

// ==================================================
// PRUEBA 6: SERVICIO NO DISPONIBLE
// ==================================================

test('Diferencia una sesion invalida de un fallo del servidor', async () => {

    const { createAuthApi } = await modulePromise;

    const api = createAuthApi(async () =>
        Response.json(
            { errorMessage: 'Servicio no disponible.' },
            { status: 503 }
        )
    );

    await assert.rejects(
        api.getSession(),
        { status: 503 }
    );
});

// ==================================================
// PRUEBA 7: CIERRE DE SESION
// ==================================================

test('Solicita el cierre de sesion con proteccion CSRF', async () => {

    const { createAuthApi } = await modulePromise;

    const api = createAuthApi(async (url, options) => {

        assert.equal(url, '/api/logout');
        assert.equal(options.method, 'POST');
        assert.equal(options.credentials, 'same-origin');

        assert.equal(
            options.headers['X-CSRF-Protection'],
            '1'
        );

        return new Response(null, {
            status: 204
        });
    });

    await api.logout();
});

// ==================================================
// PRUEBA 8: FALLO AL CERRAR SESION
// ==================================================

test('No confirma un cierre de sesion fallido', async () => {

    const { createAuthApi } = await modulePromise;

    const api = createAuthApi(async () =>
        Response.json(
            { errorMessage: 'Error al cerrar sesion.' },
            { status: 503 }
        )
    );

    await assert.rejects(
        api.logout(),
        { status: 503 }
    );
});

// ==================================================
// PRUEBA 9: RESPUESTA INVALIDA
// ==================================================

test('Rechaza perfiles institucionales invalidos', async () => {

    const { createAuthApi } = await modulePromise;

    const api = createAuthApi(async () =>
        Response.json({})
    );

    await assert.rejects(
        api.getSession(),
        { status: 502 }
    );
});

// ==================================================
// PRUEBA 10: ERROR DE CONEXION
// ==================================================

test('Controla errores de conexion con el backend', async () => {

    const { createAuthApi } = await modulePromise;

    const api = createAuthApi(async () => {

        throw new Error('Network error');
    });

    await assert.rejects(
        api.login('estudiante', 'prueba'),
        { status: 0 }
    );
});
