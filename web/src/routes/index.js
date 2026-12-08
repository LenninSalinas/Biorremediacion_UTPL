
const express = require('express');

// Importación de routers
const authRoutes = require('./auth.routes');

// Router principal de la API
const router = express.Router();

// ==================================================
// REGISTRO DE RUTAS
// ==================================================

// Autenticación institucional
router.use('/', authRoutes);

module.exports = router;
