const express = require('express');

const {
    loginController
} = require('../controllers/auth.controller');

const {
    loginRateLimit
} = require('../middlewares/rateLimit.middleware');

const {
    requireAuth
} = require('../middlewares/auth.middleware');

const {
    requireCsrfProtection
} = require('../middlewares/csrf.middleware');

const {
    getSessionController,
    logoutController
} = require('../controllers/session.controller');

// Inicializacion del router de autenticacion
const router = express.Router();

/**
 * POST /api/login-proxy
 *
 * Autenticacion mediante la API institucional UTPL
 */
router.post(
    '/login-proxy',
    requireCsrfProtection,
    loginRateLimit,
    loginController
);

/**
 * GET /api/session
 *
 * Consulta el perfil del usuario autenticado
 */
router.get(
    '/session',
    requireAuth,
    getSessionController
);

/**
 * POST /api/logout
 *
 * Revoca la sesion de autenticacion
 */
router.post(
    '/logout',
    requireCsrfProtection,
    logoutController
);

module.exports = router;
