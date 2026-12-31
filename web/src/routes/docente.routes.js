const express = require('express');

const ROLES = require('../config/roles');

const {
    requireAuth
} = require('../middlewares/auth.middleware');

const {
    requireCsrfProtection
} = require('../middlewares/csrf.middleware');

const {
    requireRole
} = require('../middlewares/role.middleware');

const {
    consultarPracticasController,
    consultarEstudianteController
} = require('../controllers/docente.controller');

// Inicializacion del router docente
const router = express.Router();

// Todas las rutas son exclusivas para docentes
router.use(
    requireCsrfProtection,
    requireAuth,
    requireRole(ROLES.DOCENTE)
);

// Son consultas, pero usan POST para que la cedula o el correo
// buscados viajen en el cuerpo y no queden en los registros de URLs

/**
 * POST /api/docente/practicas
 *
 * Resumen, grafico y estudiantes segun los filtros
 */
router.post('/practicas', consultarPracticasController);

/**
 * POST /api/docente/estudiantes/:id
 *
 * Detalle de las practicas de un estudiante
 */
router.post('/estudiantes/:id', consultarEstudianteController);

module.exports = router;
