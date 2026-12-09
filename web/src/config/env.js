const path = require('path');

require('dotenv').config({
    path: path.resolve(__dirname, '../../.env'),
    quiet: true
});

const env = Object.freeze({
    PORT: process.env.PORT || 3000,
    NODE_ENV: process.env.NODE_ENV || 'development',

    // API institucional UTPL
    API_URL: process.env.API_URL,
    AUTH_TOKEN: process.env.AUTH_TOKEN,

    // PostgreSQL
    DB_HOST: process.env.DB_HOST,
    DB_PORT: Number(process.env.DB_PORT || 5432),
    DB_NAME: process.env.DB_NAME || 'postgres',
    DB_USER: process.env.DB_USER,
    DB_PASSWORD: process.env.DB_PASSWORD,
    DB_POOL_MAX: Number(process.env.DB_POOL_MAX || 5),
    DB_SSL_CA_FILE: process.env.DB_SSL_CA_FILE,
});

module.exports = env;
