const test = require('node:test');
const assert = require('node:assert/strict');

const {
    createSession,
    validateAndTouchSession,
    revokeSession
} = require('../../src/repositories/sesiones.repository');

const {
    SESSION_MAX_AGE_MS,
    SESSION_IDLE_TIMEOUT_MS
} = require('../../src/config/session');

const tokenHash = 'a'.repeat(64);
const idUsuario = 1;

// ==================================================
// PRUEBA 1: CREACION DE SESION
// ==================================================

test('Registra una nueva sesion de autenticacion', async () => {

    const expectedSession = {
        id_usuario: idUsuario,
        creada_en: new Date(),
        expira_en: new Date(
            Date.now() + SESSION_MAX_AGE_MS
        )
    };

    const db = {

        query: async (query, values) => {

            assert.match(
                query,
                /INSERT INTO public\.sesiones_auth/i
            );

            assert.deepEqual(values, [
                tokenHash,
                idUsuario,
                SESSION_MAX_AGE_MS
            ]);

            return {
                rows: [expectedSession]
            };
        }
    };

    const result = await createSession(
        tokenHash,
        idUsuario,
        db
    );

    assert.deepEqual(result, expectedSession);
});

// ==================================================
// PRUEBA 2: ERROR DURANTE LA CREACION
// ==================================================

test('Propaga errores al crear una sesion', async () => {

    const db = {

        query: async () => {

            throw Object.assign(
                new Error('Token duplicado'),
                { code: '23505' }
            );
        }
    };

    await assert.rejects(
        () => createSession(tokenHash, idUsuario, db),
        { code: '23505' }
    );
});

// ==================================================
// PRUEBA 3: VALIDACION Y ACTUALIZACION
// ==================================================

test('Valida una sesion y actualiza su actividad', async () => {

    const expectedSession = {
        id_usuario: idUsuario,
        username: 'estudiante',
        nombres: 'Estudiante',
        apellidos: 'Prueba',
        rol: 'estudiante'
    };

    const db = {

        query: async (query, values) => {

            assert.match(
                query,
                /UPDATE public\.sesiones_auth AS s/i
            );

            assert.match(
                query,
                /s\.revocada_en IS NULL/i
            );

            assert.match(
                query,
                /s\.expira_en > statement_timestamp\(\)/i
            );

            assert.match(
                query,
                /s\.ultima_actividad_en\s*>/i
            );

            assert.match(
                query,
                /FROM public\.usuarios AS u/i
            );

            assert.deepEqual(values, [
                tokenHash,
                SESSION_IDLE_TIMEOUT_MS
            ]);

            return {
                rows: [expectedSession]
            };
        }
    };

    const result = await validateAndTouchSession(
        tokenHash,
        db
    );

    assert.deepEqual(result, expectedSession);
});

// ==================================================
// PRUEBA 4: SESION NO VALIDA
// ==================================================

test('Devuelve null cuando la sesion no es valida', async () => {

    const db = {

        query: async () => ({
            rows: []
        })
    };

    const result = await validateAndTouchSession(
        tokenHash,
        db
    );

    assert.equal(result, null);
});

// ==================================================
// PRUEBA 5: REVOCACION DE SESION
// ==================================================

test('Revoca una sesion existente', async () => {

    const db = {

        query: async (query, values) => {

            assert.match(
                query,
                /SET revocada_en/i
            );

            assert.match(
                query,
                /revocada_en IS NULL/i
            );

            assert.deepEqual(values, [tokenHash]);

            return {
                rowCount: 1
            };
        }
    };

    const result = await revokeSession(
        tokenHash,
        db
    );

    assert.equal(result, true);
});

// ==================================================
// PRUEBA 6: SESION PREVIAMENTE REVOCADA O INEXISTENTE
// ==================================================

test('Controla la revocacion de una sesion inexistente o revocada',
    async () => {

        const db = {

            query: async () => ({
                rowCount: 0
            })
        };

        const result = await revokeSession(
            tokenHash,
            db
        );

        assert.equal(result, false);
    }
);

// ==================================================
// PRUEBA 7: ERRORES DE CONEXION
// ==================================================

test('Propaga errores de conexion durante validacion y revocacion',
    async () => {

        const db = {

            query: async () => {

                throw Object.assign(
                    new Error('Conexion no disponible'),
                    { code: 'ECONNREFUSED' }
                );
            }
        };

        await assert.rejects(
            () => validateAndTouchSession(tokenHash, db),
            { code: 'ECONNREFUSED' }
        );

        await assert.rejects(
            () => revokeSession(tokenHash, db),
            { code: 'ECONNREFUSED' }
        );
    }
);
