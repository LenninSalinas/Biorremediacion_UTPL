const test = require('node:test');
const assert = require('node:assert/strict');
const { randomUUID } = require('node:crypto');

const {
    upsertUsuario
} = require('../../src/repositories/usuarios.repository');

test(
    'Registra y actualiza un usuario en PostgreSQL sin duplicarlo',
    {
        skip: process.env.RUN_DB_TESTS !== '1'
    },
    async () => {

        const { pool } = require('../../src/config/database');

        let client;
        let transactionStarted = false;

        try {

            client = await pool.connect();

            // Verificar que se utiliza el rol de la aplicación
            const context = await client.query(
                'SELECT current_user AS usuario'
            );

            assert.equal(
                context.rows[0].usuario,
                'biorremediacion_app'
            );

            // Iniciar una transacción temporal
            await client.query('BEGIN');

            transactionStarted = true;

            const identificador = randomUUID()
                .replace(/-/g, '');

            const usuario = {
                username: `prueba_repo_${identificador}`,
                identificacion: identificador.slice(0, 20),
                nombres: 'Estudiante Prueba',
                apellidos: 'Integracion',
                genero: 'M',
                rol: 'estudiante',
                tipo_cuenta: 'utpl'
            };

            // 1. Registrar un usuario
            const registrado = await upsertUsuario(
                usuario,
                client
            );

            assert.ok(
                Number.isInteger(registrado.id_usuario)
            );

            assert.equal(
                registrado.username,
                usuario.username
            );

            assert.equal(
                registrado.rol,
                'estudiante'
            );

            // 2. Actualizar el usuario existente
            const actualizado = await upsertUsuario(
                {
                    ...usuario,
                    nombres: 'Estudiante Actualizado'
                },
                client
            );

            // Debe conservar el mismo identificador
            assert.equal(
                actualizado.id_usuario,
                registrado.id_usuario
            );

            // 3. Verificar que no existen duplicados
            const resultado = await client.query(
                `SELECT id_usuario, nombres
                 FROM public.usuarios
                 WHERE username = $1`,
                [usuario.username]
            );

            assert.equal(resultado.rowCount, 1);

            assert.equal(
                resultado.rows[0].nombres,
                'Estudiante Actualizado'
            );

            // 4. Verificar conflictos de identidad
            await assert.rejects(
                () => upsertUsuario(
                    {
                        ...usuario,
                        identificacion: 'CONFLICTO-PRUEBA'
                    },
                    client
                ),
                {
                    code: 'USER_IDENTITY_CONFLICT'
                }
            );

            // Revertir los cambios realizados
            await client.query('ROLLBACK');

            transactionStarted = false;

            // 5. Confirmar que no quedan registros de prueba
            const limpieza = await client.query(
                `SELECT id_usuario
                 FROM public.usuarios
                 WHERE username = $1`,
                [usuario.username]
            );

            assert.equal(limpieza.rowCount, 0);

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
