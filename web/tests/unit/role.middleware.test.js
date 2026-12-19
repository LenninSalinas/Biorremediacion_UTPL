const { test } = require('node:test');
const assert = require('node:assert/strict');

const {
    requireRole
} = require('../../src/middlewares/role.middleware');

/**
 * Ejecuta el middleware utilizando
 * objetos simulados de Express
 */
function executeMiddleware(middleware, req) {

    const result = {
        status: null,
        body: null,
        headers: {},
        nextCalled: false
    };

    const res = {

        setHeader(name, value) {

            result.headers[name] = value;

            return this;
        },

        status(code) {

            result.status = code;

            return this;
        },

        json(body) {

            result.body = body;

            return this;
        }
    };

    const next = () => {

        result.nextCalled = true;
    };

    middleware(req, res, next);

    return result;
}

// ==================================================
// PRUEBA 1: ESTUDIANTE AUTORIZADO
// ==================================================

test('Permite el acceso a un estudiante autorizado', () => {

    const result = executeMiddleware(
        requireRole('estudiante'),
        {
            auth: {
                role: 'estudiante'
            }
        }
    );

    assert.equal(result.nextCalled, true);
    assert.equal(result.status, null);
});

// ==================================================
// PRUEBA 2: DOCENTE AUTORIZADO
// ==================================================

test('Permite el acceso a un docente autorizado', () => {

    const result = executeMiddleware(
        requireRole('docente'),
        {
            auth: {
                role: 'docente'
            }
        }
    );

    assert.equal(result.nextCalled, true);
});

// ==================================================
// PRUEBA 3: ACCESO SIN AUTENTICACION
// ==================================================

test('Rechaza peticiones sin autenticacion', () => {

    const result = executeMiddleware(
        requireRole('estudiante'),
        {}
    );

    assert.equal(result.status, 401);
    assert.equal(result.nextCalled, false);
});

// ==================================================
// PRUEBA 4: ROL SIN PERMISOS
// ==================================================

test('Impide que un estudiante acceda a recursos docentes', () => {

    const result = executeMiddleware(
        requireRole('docente'),
        {
            auth: {
                role: 'estudiante'
            }
        }
    );

    assert.equal(result.status, 403);
    assert.equal(result.nextCalled, false);

    assert.equal(
        result.headers['Cache-Control'],
        'no-store'
    );
});

// ==================================================
// PRUEBA 5: ROLES DESCONOCIDOS
// ==================================================

test('Deniega el acceso a roles desconocidos', () => {

    const result = executeMiddleware(
        requireRole('estudiante', 'docente'),
        {
            auth: {
                role: 'desconocido'
            }
        }
    );

    assert.equal(result.status, 403);
    assert.equal(result.nextCalled, false);
});

// ==================================================
// PRUEBA 6: MULTIPLES ROLES
// ==================================================

test('Permite configurar multiples roles autorizados', () => {

    const middleware = requireRole(
        'estudiante',
        'docente'
    );

    for (const role of ['estudiante', 'docente']) {

        const result = executeMiddleware(
            middleware,
            {
                auth: { role }
            }
        );

        assert.equal(result.nextCalled, true);
    }
});

// ==================================================
// PRUEBA 7: MANIPULACION DEL ROL
// ==================================================

test('Ignora roles enviados mediante parametros, cuerpo y cabeceras', () => {

    const result = executeMiddleware(
        requireRole('docente'),
        {
            auth: {
                role: 'estudiante'
            },

            body: {
                role: 'docente'
            },

            query: {
                role: 'docente'
            },

            headers: {
                'x-role': 'docente'
            }
        }
    );

    assert.equal(result.status, 403);
    assert.equal(result.nextCalled, false);
});

// ==================================================
// PRUEBA 8: ROLES INVALIDOS EN LA SESION
// ==================================================

test('Rechaza sesiones con roles invalidos', () => {

    const middleware = requireRole('docente');

    const invalidRoles = [
        null,
        undefined,
        '',
        123,
        ['docente'],
        'DOCENTE'
    ];

    for (const role of invalidRoles) {

        const result = executeMiddleware(
            middleware,
            {
                auth: { role }
            }
        );

        assert.equal(result.status, 403);
        assert.equal(result.nextCalled, false);
    }
});

// ==================================================
// PRUEBA 9: CONFIGURACION INCORRECTA
// ==================================================

test('Rechaza configuraciones de roles invalidas', () => {

    assert.throws(
        () => requireRole(),
        TypeError
    );

    assert.throws(
        () => requireRole(''),
        TypeError
    );

    assert.throws(
        () => requireRole(null),
        TypeError
    );

    assert.throws(
        () => requireRole(' docente '),
        TypeError
    );
});
