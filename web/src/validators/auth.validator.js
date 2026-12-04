/**
 * Valida las credenciales recibidas en el inicio de sesión.
 * Nunca se confía únicamente en las validaciones del frontend.
 */
function validateLogin(body) {
    const { username, password } = body || {};

    const validUsername =
        typeof username === 'string' &&
        /^[A-Za-z0-9._-]{1,64}$/.test(username);

    const validPassword =
        typeof password === 'string' &&
        password.length >= 1 &&
        password.length <= 128;

    return validUsername && validPassword;
}

module.exports = {
    validateLogin
};
