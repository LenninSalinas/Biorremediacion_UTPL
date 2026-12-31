const express = require('express');

// Importación de routers
const authRoutes = require('./auth.routes');
const partidasRoutes = require('./partidas.routes');
const docenteRoutes = require('./docente.routes');

// Router principal de la API
const router = express.Router();

// ==================================================
// REGISTRO DE RUTAS
// ==================================================

// Autenticación institucional
router.use('/', authRoutes);

// Inicio y fin de las prácticas en el simulador
router.use('/partidas', partidasRoutes);

// Panel de seguimiento para docentes
router.use('/docente', docenteRoutes);

module.exports = router;
