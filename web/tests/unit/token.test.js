const test = require('node:test');
const assert = require('node:assert/strict');

const { createHash } = require('node:crypto');

const {
    generateSessionToken,
    isValidSessionToken,
    hashSessionToken
} = require('../../src/utils/token');

const {
    SESSION_MAX_AGE_MS,
    SESSION_IDLE_TIMEOUT_MS
} = require('../../src/config/session');

test('Genera tokens con formato hexadecimal valido', () => {

    const token = generateSessionToken();

    assert.equal(typeof token, 'string');
    assert.equal(token.length, 64);

    assert.match(token, /^[0-9a-f]{64}$/);
});

test('Genera tokens diferentes en llamadas consecutivas', () => {

    const token1 = generateSessionToken();
    const token2 = generateSessionToken();

    assert.notEqual(token1, token2);
});

test('Acepta tokens de sesion validos', () => {

    const token = generateSessionToken();

    assert.equal(isValidSessionToken(token), true);
});

test('Rechaza tokens con formato invalido', () => {

    const invalidTokens = [
        null,
        undefined,
        123,
        {},
        [],
        '',
        'a'.repeat(63),
        'a'.repeat(65),
        'z'.repeat(64),
        'A'.repeat(64),
        'a'.repeat(63) + '\n'
    ];

    for (const token of invalidTokens) {

        assert.equal(isValidSessionToken(token), false);
    }
});

test('Genera un hash SHA-256 determinista', () => {

    const token = generateSessionToken();

    const hash1 = hashSessionToken(token);
    const hash2 = hashSessionToken(token);

    const expectedHash = createHash('sha256')
        .update(token, 'utf8')
        .digest('hex');

    assert.equal(hash1, hash2);
    assert.equal(hash1, expectedHash);
    assert.equal(hash1.length, 64);
    assert.notEqual(hash1, token);
});

test('Genera hashes diferentes para tokens diferentes', () => {

    const token1 = 'a'.repeat(64);
    const token2 = 'b'.repeat(64);

    assert.notEqual(
        hashSessionToken(token1),
        hashSessionToken(token2)
    );
});

test('Rechaza el hashing de tokens invalidos', () => {

    assert.throws(
        () => hashSessionToken('token-invalido'),
        {
            name: 'TypeError',
            message: 'INVALID_SESSION_TOKEN'
        }
    );
});

test('Mantiene los tiempos de expiracion configurados', () => {

    assert.equal(
        SESSION_MAX_AGE_MS,
        28800000
    );

    assert.equal(
        SESSION_IDLE_TIMEOUT_MS,
        1800000
    );

    assert.ok(
        SESSION_IDLE_TIMEOUT_MS < SESSION_MAX_AGE_MS
    );
});
