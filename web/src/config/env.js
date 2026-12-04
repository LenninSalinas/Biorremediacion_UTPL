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
    AUTH_TOKEN: process.env.AUTH_TOKEN
});

module.exports = env;
