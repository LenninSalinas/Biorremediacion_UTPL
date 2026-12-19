const test = require('node:test');
const assert = require('node:assert/strict');

const {
    SESSION_COOKIE_NAME
} = require('../../src/config/session');

const {
    getSessionToken
} = require('../../src/utils/cookies');

const {
    requireAuth
} = require('../../src/middlewares/auth.middleware');

const sesionesService = require(
    '../../src/services/sesiones.service'
);

const token = 'a'.repeat(64);

const validCookie =
    `${SESSION_COOKIE_NAME}=${token}`;

const expiresAt = new Date(
    '2030-01-01T08:00:00Z'
);

// Simular los objetos de Express
function createResponse() {

    return {

        statusCode: 200,

        headers: {},

        body: null,

        setHeader(name, value) {

            this.headers[name.toLowerCase()] = value;
        },

        status(code) {

            this.statusCode = code;

            return this;
        },

        json(data) {

            this.body = data;

            return this;
        }
    };
}

// ==================================================
// PRUEBA 1: LEER COOKIE VALIDA
// ==================================================

test('Extrae el token de autenticacion entre varias cookies', () => {

    const header =
        `preferencias=es; ${validCookie}; tema=dark`;

    assert.equal(
        getSessionToken(header),
        token
    );
});

// ==================================================
// PRUEBA 2: COOKIE AUSENTE
// ==================================================

test('Devuelve null cuando no existe la cookie de autenticacion', () => {

    assert.equal(getSessionToken(undefined), null);

    assert.equal(getSessionToken(null), null);

    assert.equal(getSessionToken('tema=dark'), null);

    assert.equal(getSessionToken(''), null);
});

// ==================================================
// PRUEBA 3: TOKEN INVALIDO
// ==================================================

test('Rechaza cookies con tokens invalidos', () => {

    const invalidCookies = [

        `${SESSION_COOKIE_NAME}=invalido`,

        `${SESSION_COOKIE_NAME}=`,

        `${SESSION_COOKIE_NAME}=${'z'.repeat(64)}`,

        `${SESSION_COOKIE_NAME}=${token}\n`
    ];

    for (const header of invalidCookies) {

        assert.equal(
            getSessionToken(header),
            null
        );
    }
});

// ==================================================
// PRUEBA 4: COOKIE DUPLICADA
// ==================================================

test('Rechaza cookies de autenticacion duplicadas', () => {

    assert.equal(
        getSessionToken(
            `${validCookie}; ${validCookie}`
        ),
        null
    );
});

// ==================================================
// PRUEBA 5: AUTENTICACION EXITOSA
// ==================================================

test('Permite el acceso cuando la sesion es valida', async (t) => {

    const session = {

        id_usuario: 4,

        username: 'estudiante',

        nombres: 'Estudiante',

        apellidos: 'Prueba',

        rol: 'estudiante',

        expira_en: expiresAt
    };

    const mock = t.mock.method(
        sesionesService,
        'validateAuthSession',
        async () => session
    );

    const req = {
        headers: {
            cookie: validCookie
        }
    };

    const res = createResponse();

    const next = t.mock.fn();

    await requireAuth(req, res, next);

    assert.equal(next.mock.calls.length, 1);

    assert.deepEqual(req.auth, {

        idUsuario: 4,

        username: 'estudiante',

        firstName: 'Estudiante',

        lastName: 'Prueba',

        role: 'estudiante',

        expiresAt
    });

    assert.deepEqual(
        mock.mock.calls[0].arguments,
        [token]
    );

    assert.equal(
        res.headers['cache-control'],
        'no-store'
    );
});

// ==================================================
// PRUEBA 6: PETICION SIN COOKIE
// ==================================================

test('Rechaza peticiones sin cookie de autenticacion', async (t) => {

    const mock = t.mock.method(
        sesionesService,
        'validateAuthSession',
        async () => {
            throw new Error('No debe consultar la sesion');
        }
    );

    const req = {
        headers: {},
        body: {
            token,
            idUsuario: 1,
            role: 'docente'
        }
    };

    const res = createResponse();

    const next = t.mock.fn();

    await requireAuth(req, res, next);

    assert.equal(res.statusCode, 401);

    assert.equal(next.mock.calls.length, 0);

    assert.equal(mock.mock.calls.length, 0);

    assert.equal(req.auth, undefined);
});

// ==================================================
// PRUEBA 7: TOKEN CON FORMATO INVALIDO
// ==================================================

test('Rechaza tokens invalidos sin consultar la sesion', async (t) => {

    const mock = t.mock.method(
        sesionesService,
        'validateAuthSession',
        async () => {
            throw new Error('Consulta inesperada');
        }
    );

    const req = {

        headers: {
            cookie: `${SESSION_COOKIE_NAME}=invalido`
        }
    };

    const res = createResponse();

    const next = t.mock.fn();

    await requireAuth(req, res, next);

    assert.equal(res.statusCode, 401);

    assert.equal(next.mock.calls.length, 0);

    assert.equal(mock.mock.calls.length, 0);
});

// ==================================================
// PRUEBA 8: SESION NO VALIDA
// ==================================================

test('Rechaza sesiones inexistentes, expiradas o revocadas',
    async (t) => {

        const mock = t.mock.method(
            sesionesService,
            'validateAuthSession',
            async () => null
        );

        const req = {

            headers: {
                cookie: validCookie
            }
        };

        const res = createResponse();

        const next = t.mock.fn();

        await requireAuth(req, res, next);

        assert.equal(res.statusCode, 401);

        assert.equal(next.mock.calls.length, 0);

        assert.equal(mock.mock.calls.length, 1);
    }
);

// ==================================================
// PRUEBA 9: ERROR DE BASE DE DATOS
// ==================================================

test('Impide el acceso si falla el servicio de sesiones', async (t) => {

    t.mock.method(
        sesionesService,
        'validateAuthSession',
        async () => {
            throw new Error('Conexion no disponible');
        }
    );

    const req = {

        headers: {
            cookie: validCookie
        }
    };

    const res = createResponse();

    const next = t.mock.fn();

    await requireAuth(req, res, next);

    assert.equal(res.statusCode, 503);

    assert.equal(next.mock.calls.length, 0);

    assert.equal(req.auth, undefined);
});

// ==================================================
// PRUEBA 10: COOKIES DUPLICADAS
// ==================================================

test('Rechaza peticiones con cookies de sesion duplicadas',
    async (t) => {

        const mock = t.mock.method(
            sesionesService,
            'validateAuthSession',
            async () => {
                throw new Error('Consulta inesperada');
            }
        );

        const req = {

            headers: {
                cookie:
                    `${validCookie}; ${validCookie}`
            }
        };

        const res = createResponse();

        const next = t.mock.fn();

        await requireAuth(req, res, next);

        assert.equal(res.statusCode, 401);

        assert.equal(next.mock.calls.length, 0);

        assert.equal(mock.mock.calls.length, 0);
    }
);
