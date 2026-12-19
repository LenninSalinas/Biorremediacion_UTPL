/**
 * Valida un campo de texto según las restricciones
 * del esquema PostgreSQL
 */
function validateText(value, field, maxLength, required = false) {

    if (value === undefined || value === null) {
        if (required) {
            throw new Error(`Campo obligatorio: ${field}`);
        }

        return null;
    }

    if (typeof value !== 'string') {
        throw new Error(`Tipo inválido: ${field}`);
    }

    const text = value.trim();

    if (!text) {
        if (required) {
            throw new Error(`Campo obligatorio: ${field}`);
        }

        return null;
    }

    if (Array.from(text).length > maxLength) {
        throw new Error(`Longitud inválida: ${field}`);
    }

    return text;
}

/**
 * Valida y transforma el perfil institucional UTPL
 * al esquema de la tabla usuarios
 */
function validateInstitutionalUser(data) {

    if (!data || typeof data !== 'object' || Array.isArray(data)) {
        throw new Error('INVALID_INSTITUTIONAL_USER');
    }

    if (data.active !== true) {
        throw new Error('INACTIVE_ACCOUNT');
    }

    return {
        username: validateText(data.username, 'username', 50, true),

        identificacion: validateText(
            data.identification, 'identificacion', 20
        ),

        nombres: validateText(
            data.firstName, 'nombres', 100, true
        ),

        apellidos: validateText(
            data.lastName, 'apellidos', 100
        ),

        genero: validateText(
            data.genere, 'genero', 1
        ),

        rol: validateText(
            data.role?.code, 'rol', 30, true
        ),

        tipo_cuenta: validateText(
            data.type, 'tipo_cuenta', 20
        )
    };
}

module.exports = {
    validateInstitutionalUser
};
