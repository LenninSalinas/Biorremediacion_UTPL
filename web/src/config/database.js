const { Pool } = require('pg');
const fs = require('node:fs');
const path = require('node:path');
const env = require('./env');

// Validar las variables de conexión obligatorias
const requiredVariables = [
    'DB_HOST',
    'DB_USER',
    'DB_PASSWORD',
    'DB_SSL_CA_FILE'
];

for (const variable of requiredVariables) {
    if (!env[variable]) {
        throw new Error(
            `Variable de base de datos requerida: ${variable}`
        );
    }
}

if (!Number.isInteger(env.DB_POOL_MAX) || env.DB_POOL_MAX < 1) {
    throw new Error('DB_POOL_MAX inválido');
}

if (!Number.isInteger(env.DB_PORT) ||
    env.DB_PORT < 1 || env.DB_PORT > 65535) {
    throw new Error('DB_PORT inválido');
}

// Cargar el certificado SSL de Supabase
const certificatePath = path.resolve(
    __dirname,
    '../..',
    env.DB_SSL_CA_FILE
);

const certificate = fs.readFileSync(certificatePath, 'utf8');

// Configurar el pool de conexiones
const pool = new Pool({
    host: env.DB_HOST,
    port: env.DB_PORT,
    database: env.DB_NAME,
    user: env.DB_USER,
    password: env.DB_PASSWORD,

    ssl: {
        ca: certificate,
        rejectUnauthorized: true
    },

    max: env.DB_POOL_MAX,
    idleTimeoutMillis: 30000,
    connectionTimeoutMillis: 10000,
    statement_timeout: 10000,
    keepAlive: true
});

// Gestionar errores inesperados del pool
pool.on('error', (error) => {
    console.error('[DATABASE ERROR]', {
        name: error.name,
        code: error.code
    });
});

// Verificar la conexión con PostgreSQL
async function checkConnection() {
    const result = await pool.query(`
        SELECT
            current_database() AS database,
            current_user AS usuario,
            NOW() AS fecha
    `);

    return result.rows[0];
}

module.exports = {
    pool,
    checkConnection
};
