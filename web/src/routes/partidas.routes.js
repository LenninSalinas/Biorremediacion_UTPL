const express = require('express');

const {
    requireAuth
} = require('../middlewares/auth.middleware');

const {
    requireCsrfProtection
} = require('../middlewares/csrf.middleware');

const {
    iniciarPartidaController,
    actividadPartidaController,
    finalizarPartidaController
} = require('../controllers/partidas.controller');

// Inicializacion del router de partidas
const router = express.Router();

// Todas las rutas modifican datos y requieren una sesion
router.use(requireCsrfProtection, requireAuth);

/**
 * POST /api/partidas
 *
 * Registra la hora de inicio de una practica
 */
router.post('/', iniciarPartidaController);

/**
 * POST /api/partidas/:id/actividad
 *
 * Actualiza la hora de fin provisional
 */
router.post('/:id/actividad', actividadPartidaController);

/**
 * POST /api/partidas/:id/finalizar
 *
 * Registra la hora de fin definitiva
 */
router.post('/:id/finalizar', finalizarPartidaController);

module.exports = router;
