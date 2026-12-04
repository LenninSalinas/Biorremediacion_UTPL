const test = require('node:test');
const assert = require('node:assert/strict');

const { validateLogin } = require(
    '../../src/validators/auth.validator'
);

test('Acepta credenciales con formato valido', () => {
    assert.equal(
        validateLogin({
            username: 'estudiante.1',
            password: 'prueba123'
        }),
        true
    );
});

test('Rechaza campos inexistentes', () => {
    assert.equal(validateLogin({}), false);
});

test('Rechaza un cuerpo nulo', () => {
    assert.equal(validateLogin(null), false);
});

test('Rechaza usuarios numericos', () => {
    assert.equal(
        validateLogin({
            username: 123,
            password: 'prueba123'
        }),
        false
    );
});

test('Rechaza caracteres no permitidos', () => {
    assert.equal(
        validateLogin({
            username: 'usuario@!',
            password: 'prueba123'
        }),
        false
    );
});

test('Rechaza contrasenas vacias', () => {
    assert.equal(
        validateLogin({
            username: 'estudiante',
            password: ''
        }),
        false
    );
});

test('Rechaza usuarios demasiado largos', () => {
    assert.equal(
        validateLogin({
            username: 'a'.repeat(65),
            password: 'prueba123'
        }),
        false
    );
});

test('Rechaza contrasenas demasiado largas', () => {
    assert.equal(
        validateLogin({
            username: 'estudiante',
            password: 'a'.repeat(129)
        }),
        false
    );
});
