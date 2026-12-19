const test = require('node:test');
const assert = require('node:assert/strict');
const { randomUUID } = require('node:crypto');

const {
    upsertUsuario
} = require('../../src/repositories/usuarios.repository');

const {
    createSession,
    validateAndTouchSession,
    revokeSession
} = require('../../src/repositories/sesiones.repository');

const {
    generateSessionToken,
    hashSessionToken
} = require('../../src/utils/token');

const {
    SESSION_MAX_AGE_MS
} = require('../../src/config/session');

test(
    'Gestiona el ciclo de vida de sesiones en PostgreSQL',
    {
        skip: process.env.RUN_DB_TESTS !== '1'
    },
    async () => {

        const { pool } = require('../../src/config/database');

        let client;
        let transactionStarted = false;

        try {

            client = await pool.connect();

            // Verificar el rol utilizado
            const context = await client.query(
                'SELECT current_user AS usuario'
            );

            assert.equal(
                context.rows[0].usuario,
                'biorremediacion_app'
            );

            // Iniciar una transaccion temporal
            await client.query('BEGIN');

            transactionStarted = true;

            // Crear un usuario ficticio
            const username = 'prueba_auth_' +
                randomUUID().replace(/-/g, '');

            const usuario = await upsertUsuario(
                {
                    username,
                    identificacion: null,
                    nombres: 'Usuario Prueba',
                    apellidos: 'Sesion',
                    genero: null,
                    rol: 'estudiante',
                    tipo_cuenta: 'utpl'
                },
                client
            );

            // ==================================================
            // 1. CREAR UNA SESION
            // ==================================================

            const token = generateSessionToken();

            const tokenHash = hashSessionToken(token);

            const session = await createSession(
                tokenHash,
                usuario.id_usuario,
                client
            );

            assert.equal(
                session.id_usuario,
                usuario.id_usuario
            );

            assert.equal(
                session.expira_en.getTime() -
                session.creada_en.getTime(),
                SESSION_MAX_AGE_MS
            );

            // Verificar que PostgreSQL almacena el hash
            const stored = await client.query(
                `SELECT token_hash
                 FROM public.sesiones_auth
                 WHERE token_hash = $1`,
                [tokenHash]
            );

            assert.equal(stored.rowCount, 1);

            assert.equal(
                stored.rows[0].token_hash,
                tokenHash
            );

            assert.notEqual(
                stored.rows[0].token_hash,
                token
            );

            // ==================================================
            // 2. VALIDAR Y ACTUALIZAR ACTIVIDAD
            // ==================================================

            await client.query('SELECT pg_sleep(0.02)');

            const activeSession =
                await validateAndTouchSession(
                    tokenHash,
                    client
                );

            assert.ok(activeSession);

            assert.equal(
                activeSession.id_usuario,
                usuario.id_usuario
            );

            assert.equal(
                activeSession.rol,
                'estudiante'
            );

            assert.ok(
                activeSession.ultima_actividad_en.getTime() >
                session.creada_en.getTime()
            );

            assert.equal(
                activeSession.expira_en.getTime(),
                session.expira_en.getTime()
            );

            // ==================================================
            // 3. SESION INEXISTENTE
            // ==================================================

            const nonexistentHash = hashSessionToken(
                generateSessionToken()
            );

            assert.equal(
                await validateAndTouchSession(
                    nonexistentHash,
                    client
                ),
                null
            );

            // ==================================================
            // 4. SESION EXPIRADA POR INACTIVIDAD
            // ==================================================

            const inactiveHash = hashSessionToken(
                generateSessionToken()
            );

            await client.query(
                `INSERT INTO public.sesiones_auth (
                    token_hash,
                    id_usuario,
                    creada_en,
                    ultima_actividad_en,
                    expira_en
                )
                VALUES (
                    $1,
                    $2,
                    statement_timestamp() - INTERVAL '1 hour',
                    statement_timestamp() - INTERVAL '31 minutes',
                    statement_timestamp() + INTERVAL '7 hours'
                )`,
                [inactiveHash, usuario.id_usuario]
            );

            assert.equal(
                await validateAndTouchSession(
                    inactiveHash,
                    client
                ),
                null
            );

            // ==================================================
            // 5. SESION CON EXPIRACION ABSOLUTA
            // ==================================================

            const expiredHash = hashSessionToken(
                generateSessionToken()
            );

            await client.query(
                `INSERT INTO public.sesiones_auth (
                    token_hash,
                    id_usuario,
                    creada_en,
                    ultima_actividad_en,
                    expira_en
                )
                VALUES (
                    $1,
                    $2,
                    statement_timestamp()
                        - INTERVAL '8 hours 1 minute',
                    statement_timestamp()
                        - INTERVAL '2 minutes',
                    statement_timestamp()
                        - INTERVAL '1 minute'
                )`,
                [expiredHash, usuario.id_usuario]
            );

            assert.equal(
                await validateAndTouchSession(
                    expiredHash,
                    client
                ),
                null
            );

            // ==================================================
            // 6. PROTECCION DE EXPIRACION ABSOLUTA
            // ==================================================

            await client.query(
                'SAVEPOINT expiration_permission'
            );

            await assert.rejects(
                () => client.query(
                    `UPDATE public.sesiones_auth
                     SET expira_en =
                         expira_en + INTERVAL '1 hour'
                     WHERE token_hash = $1`,
                    [tokenHash]
                ),
                {
                    code: '42501'
                }
            );

            await client.query(
                'ROLLBACK TO SAVEPOINT expiration_permission'
            );

            await client.query(
                'RELEASE SAVEPOINT expiration_permission'
            );

            // ==================================================
            // 7. REVOCAR SESION
            // ==================================================

            const revoked = await revokeSession(
                tokenHash,
                client
            );

            assert.equal(revoked, true);

            assert.equal(
                await validateAndTouchSession(
                    tokenHash,
                    client
                ),
                null
            );

            // La segunda revocacion no modifica la sesion
            assert.equal(
                await revokeSession(tokenHash, client),
                false
            );

            // ==================================================
            // 8. REVERTIR LOS DATOS DE PRUEBA
            // ==================================================

            await client.query('ROLLBACK');

            transactionStarted = false;

            const remainingSessions = await client.query(
                `SELECT token_hash
                 FROM public.sesiones_auth
                 WHERE token_hash = ANY($1::text[])`,
                [[tokenHash, inactiveHash, expiredHash]]
            );

            assert.equal(remainingSessions.rowCount, 0);

            const remainingUsers = await client.query(
                `SELECT id_usuario
                 FROM public.usuarios
                 WHERE username = $1`,
                [username]
            );

            assert.equal(remainingUsers.rowCount, 0);

        } finally {

            try {

                if (client && transactionStarted) {

                    await client.query('ROLLBACK');
                }

            } finally {

                if (client) {

                    client.release();
                }

                await pool.end();
            }
        }
    }
);
