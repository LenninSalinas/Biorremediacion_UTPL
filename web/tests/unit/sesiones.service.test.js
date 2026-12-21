const test = require('node:test');
const assert = require('node:assert/strict');

const {
    createAuthSession,
    validateAuthSession,
    revokeAuthSession
} = require('../../src/services/sesiones.service');

const {
    isValidSessionToken,
    hashSessionToken
} = require('../../src/utils/token');

const sesionesRepository = require(
    '../../src/repositories/sesiones.repository'
);

const idUsuario = 1;

const token = 'a'.repeat(64);

const expiresAt = new Date(
    '2030-01-01T08:00:00Z'
);

// ==================================================
// PRUEBA 1: CREACION DE SESION
// ==================================================

test('Crea una sesion y almacena exclusivamente el hash', async (t) => {

    const mock = t.mock.method(
        sesionesRepository,
        'createSession',
        async () => ({
            id_usuario: idUsuario,
            expira_en: expiresAt
        })
    );

    const result = await createAuthSession(idUsuario);

    assert.equal(
        isValidSessionToken(result.token),
        true
    );

    assert.equal(result.expiresAt, expiresAt);

    assert.equal(
        mock.mock.calls.length,
        1
    );

    const [storedHash, storedId] =
        mock.mock.calls[0].arguments;

    assert.equal(
        storedHash,
        hashSessionToken(result.token)
    );

    assert.notEqual(storedHash, result.token);

    assert.equal(storedId, idUsuario);

    assert.equal(
        Object.hasOwn(result, 'tokenHash'),
        false
    );
});

// ==================================================
// PRUEBA 2: IDENTIFICADORES INVALIDOS
// ==================================================

test('Rechaza identificadores de usuario invalidos', async (t) => {

    const mock = t.mock.method(
        sesionesRepository,
        'createSession',
        async () => {
            throw new Error('No debe consultar PostgreSQL');
        }
    );

    const invalidIds = [
        null,
        undefined,
        '1',
        0,
        -1,
        1.5,
        2147483648
    ];

    for (const invalidId of invalidIds) {

        await assert.rejects(
            () => createAuthSession(invalidId),
            {
                name: 'TypeError',
                message: 'INVALID_SESSION_USER'
            }
        );
    }

    assert.equal(mock.mock.calls.length, 0);
});

// ==================================================
// PRUEBA 3: ERROR DURANTE LA CREACION
// ==================================================

test('Propaga errores durante la creacion de una sesion', async (t) => {

    t.mock.method(
        sesionesRepository,
        'createSession',
        async () => {

            throw Object.assign(
                new Error('Conexion no disponible'),
                { code: 'ECONNREFUSED' }
            );
        }
    );

    await assert.rejects(
        () => createAuthSession(idUsuario),
        { code: 'ECONNREFUSED' }
    );
});

// ==================================================
// PRUEBA 4: RESPUESTA INVALIDA DEL REPOSITORIO
// ==================================================

test('Rechaza registros de sesion invalidos', async (t) => {

    t.mock.method(
        sesionesRepository,
        'createSession',
        async () => null
    );

    await assert.rejects(
        () => createAuthSession(idUsuario),
        {
            message: 'INVALID_SESSION_RECORD'
        }
    );
});

// ==================================================
// PRUEBA 5: VALIDACION DE UNA SESION
// ==================================================

test('Valida una sesion mediante el hash del token', async (t) => {

    const expectedSession = {
        id_usuario: idUsuario,
        username: 'estudiante',
        rol: 'estudiante'
    };

    const mock = t.mock.method(
        sesionesRepository,
        'validateAndTouchSession',
        async () => expectedSession
    );

    const result = await validateAuthSession(token);

    assert.deepEqual(result, expectedSession);

    assert.equal(mock.mock.calls.length, 1);

    assert.deepEqual(
        mock.mock.calls[0].arguments,
        [hashSessionToken(token)]
    );
});

// ==================================================
// PRUEBA 6: TOKEN INVALIDO
// ==================================================

test('Rechaza tokens invalidos sin consultar PostgreSQL', async (t) => {

    const mock = t.mock.method(
        sesionesRepository,
        'validateAndTouchSession',
        async () => {
            throw new Error('No debe consultar PostgreSQL');
        }
    );

    assert.equal(
        await validateAuthSession('token-invalido'),
        null
    );

    assert.equal(mock.mock.calls.length, 0);
});

// ==================================================
// PRUEBA 7: SESION NO VALIDA
// ==================================================

test('Devuelve null para sesiones inexistentes o expiradas', async (t) => {

    t.mock.method(
        sesionesRepository,
        'validateAndTouchSession',
        async () => null
    );

    assert.equal(
        await validateAuthSession(token),
        null
    );
});

// ==================================================
// PRUEBA 8: REVOCACION
// ==================================================

test('Revoca una sesion utilizando el hash del token', async (t) => {

    const mock = t.mock.method(
        sesionesRepository,
        'revokeSession',
        async () => true
    );

    assert.equal(
        await revokeAuthSession(token),
        true
    );

    assert.deepEqual(
        mock.mock.calls[0].arguments,
        [hashSessionToken(token)]
    );
});

// ==================================================
// PRUEBA 9: REVOCACION CON TOKEN INVALIDO
// ==================================================

test('Rechaza revocaciones con tokens invalidos sin consultar PostgreSQL',
    async (t) => {

        const mock = t.mock.method(
            sesionesRepository,
            'revokeSession',
            async () => {
                throw new Error('No debe consultar PostgreSQL');
            }
        );

        assert.equal(
            await revokeAuthSession(null),
            false
        );

        assert.equal(mock.mock.calls.length, 0);
    }
);

// ==================================================
// PRUEBA 10: ERRORES DE CONEXION
// ==================================================

test('Propaga errores de validacion y revocacion', async (t) => {

    const databaseError = () => {

        throw Object.assign(
            new Error('Conexion no disponible'),
            { code: 'ECONNREFUSED' }
        );
    };

    t.mock.method(
        sesionesRepository,
        'validateAndTouchSession',
        databaseError
    );

    t.mock.method(
        sesionesRepository,
        'revokeSession',
        databaseError
    );

    await assert.rejects(
        () => validateAuthSession(token),
        { code: 'ECONNREFUSED' }
    );

    await assert.rejects(
        () => revokeAuthSession(token),
        { code: 'ECONNREFUSED' }
    );
});
