const { test } = require('node:test');
const assert = require('node:assert/strict');

const {
    upsertUsuario
} = require('../../src/repositories/usuarios.repository');

// Datos completamente ficticios
const usuario = {
    username: 'estudiante_prueba',
    identificacion: '0000000001',
    nombres: 'Usuario',
    apellidos: 'Prueba',
    genero: 'M',
    rol: 'estudiante',
    tipo_cuenta: 'utpl'
};

test('Registra o actualiza un usuario institucional', async () => {

    const db = {
        async query(sql, values) {

            assert.match(sql, /ON CONFLICT \(username\)/i);

            assert.deepEqual(values, [
                usuario.username,
                usuario.identificacion,
                usuario.nombres,
                usuario.apellidos,
                usuario.genero,
                usuario.rol,
                usuario.tipo_cuenta
            ]);

            return {
                rows: [{
                    id_usuario: 1,
                    username: usuario.username,
                    rol: usuario.rol
                }]
            };
        }
    };

    const result = await upsertUsuario(usuario, db);

    assert.equal(result.id_usuario, 1);
    assert.equal(result.username, usuario.username);
    assert.equal(result.rol, 'estudiante');
});

test('Controla una identificación duplicada', async () => {

    const db = {
        async query() {
            const error = new Error('Unique violation');
            error.code = '23505';
            throw error;
        }
    };

    await assert.rejects(
        upsertUsuario(usuario, db),
        { code: 'USER_IDENTITY_CONFLICT' }
    );
});

test('Rechaza conflictos de identidad institucional', async () => {

    const db = {
        async query() {
            return { rows: [] };
        }
    };

    await assert.rejects(
        upsertUsuario(usuario, db),
        { code: 'USER_IDENTITY_CONFLICT' }
    );
});

test('Propaga errores de conexión a PostgreSQL', async () => {

    const db = {
        async query() {
            const error = new Error('Connection refused');
            error.code = 'ECONNREFUSED';
            throw error;
        }
    };

    await assert.rejects(
        upsertUsuario(usuario, db),
        { code: 'ECONNREFUSED' }
    );
});
