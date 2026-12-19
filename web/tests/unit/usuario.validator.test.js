const test = require('node:test');
const assert = require('node:assert/strict');

const {
    validateInstitutionalUser
} = require('../../src/validators/usuario.validator');

// Respuesta institucional ficticia
function createInstitutionalUser() {
    return {
        id: 100,
        username: 'estudiante.prueba',
        identification: '1234567890',
        firstName: 'Estudiante',
        lastName: 'Prueba',
        genere: 'M',
        role: {
            code: 'estudiante'
        },
        type: 'utpl',
        active: true,
        permissions: []
    };
}

test('Transforma correctamente los datos institucionales', () => {

    const usuario = validateInstitutionalUser(
        createInstitutionalUser()
    );

    assert.deepEqual(usuario, {
        username: 'estudiante.prueba',
        identificacion: '1234567890',
        nombres: 'Estudiante',
        apellidos: 'Prueba',
        genero: 'M',
        rol: 'estudiante',
        tipo_cuenta: 'utpl'
    });
});

test('Rechaza una respuesta institucional nula', () => {

    assert.throws(() => {
        validateInstitutionalUser(null);
    });
});

test('Rechaza una respuesta institucional que es un arreglo', () => {

    assert.throws(() => {
        validateInstitutionalUser([]);
    });
});

test('Rechaza usuarios institucionales inactivos', () => {

    const data = createInstitutionalUser();

    data.active = false;

    assert.throws(() => {
        validateInstitutionalUser(data);
    });
});

test('Rechaza usuarios sin estado de activacion', () => {

    const data = createInstitutionalUser();

    delete data.active;

    assert.throws(() => {
        validateInstitutionalUser(data);
    });
});

test('Rechaza usuarios sin nombre de usuario', () => {

    const data = createInstitutionalUser();

    delete data.username;

    assert.throws(() => {
        validateInstitutionalUser(data);
    });
});

test('Rechaza nombres de usuario superiores a 50 caracteres', () => {

    const data = createInstitutionalUser();

    data.username = 'a'.repeat(51);

    assert.throws(() => {
        validateInstitutionalUser(data);
    });
});

test('Rechaza identificaciones superiores a 20 caracteres', () => {

    const data = createInstitutionalUser();

    data.identification = '1'.repeat(21);

    assert.throws(() => {
        validateInstitutionalUser(data);
    });
});

test('Rechaza valores de genero superiores a un caracter', () => {

    const data = createInstitutionalUser();

    data.genere = 'Masculino';

    assert.throws(() => {
        validateInstitutionalUser(data);
    });
});

test('Rechaza usuarios sin rol institucional', () => {

    const data = createInstitutionalUser();

    delete data.role;

    assert.throws(() => {
        validateInstitutionalUser(data);
    });
});

test('Elimina espacios innecesarios de los campos', () => {

    const data = createInstitutionalUser();

    data.username = '  estudiante.prueba  ';
    data.firstName = '  Estudiante  ';

    const usuario = validateInstitutionalUser(data);

    assert.equal(usuario.username, 'estudiante.prueba');
    assert.equal(usuario.nombres, 'Estudiante');
});

test('Excluye informacion que no pertenece al modelo de usuarios', () => {

    const data = createInstitutionalUser();

    data.password = 'password-ficticio';
    data.token = 'token-ficticio';

    const usuario = validateInstitutionalUser(data);

    assert.equal(Object.hasOwn(usuario, 'password'), false);
    assert.equal(Object.hasOwn(usuario, 'token'), false);
    assert.equal(Object.hasOwn(usuario, 'permissions'), false);
    assert.equal(Object.hasOwn(usuario, 'id'), false);
});
