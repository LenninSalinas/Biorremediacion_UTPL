const express = require('express');

const { loginController } = require('../controllers/auth.controller');
const { loginRateLimit } = require('../middlewares/rateLimit.middleware');

// Inicialización del router de autenticación
const router = express.Router();

/**
 * POST /api/login-proxy
 *
 * Autenticación mediante la API institucional UTPL
 */
router.post(
    '/login-proxy',
    loginRateLimit,
    loginController
);

module.exports = router;
