/**
 * Registra o actualiza un usuario institucional
 *
 * Recibe los datos previamente validados por el backend
 * Permite inyectar una conexión para realizar pruebas
 */
async function upsertUsuario(
    usuario,
    db = require('../config/database').pool
) {

    const query = `
        INSERT INTO public.usuarios AS u (
            username,
            identificacion,
            nombres,
            apellidos,
            genero,
            rol,
            tipo_cuenta
        )
        VALUES ($1, $2, $3, $4, $5, $6, $7)

        ON CONFLICT (username)
        DO UPDATE SET
            identificacion = EXCLUDED.identificacion,
            nombres = EXCLUDED.nombres,
            apellidos = EXCLUDED.apellidos,
            genero = EXCLUDED.genero,
            rol = EXCLUDED.rol,
            tipo_cuenta = EXCLUDED.tipo_cuenta

        WHERE u.identificacion IS NULL
            OR u.identificacion = EXCLUDED.identificacion

        RETURNING id_usuario, username, rol;
    `;

    const values = [
        usuario.username,
        usuario.identificacion,
        usuario.nombres,
        usuario.apellidos,
        usuario.genero,
        usuario.rol,
        usuario.tipo_cuenta
    ];

    try {
        const result = await db.query(query, values);

        // Impide actualizar una cuenta cuya identificación
        // institucional no coincide con la registrada
        if (result.rows.length === 0) {
            const error = new Error('USER_IDENTITY_CONFLICT');
            error.code = 'USER_IDENTITY_CONFLICT';
            throw error;
        }

        return result.rows[0];

    } catch (error) {

        // Conflicto con una restricción de unicidad
        if (error.code === '23505') {
            const conflict = new Error('USER_IDENTITY_CONFLICT');
            conflict.code = 'USER_IDENTITY_CONFLICT';
            throw conflict;
        }

        throw error;
    }
}

module.exports = {
    upsertUsuario
};
