const express = require('express');
const path = require('path');

// Configuración
const configureSecurity = require('./config/security');

// Rutas
const apiRoutes = require('./routes');

// Middlewares
const { errorHandler } = require('./middlewares/error.middleware');

// Inicialización de Express
const app = express();

// ==================================================
// CONFIGURACIÓN GENERAL
// ==================================================

configureSecurity(app);

// Procesamiento de peticiones JSON
app.use(express.json({ limit: '10kb' }));

// ==================================================
// RUTAS DE LA API
// ==================================================

app.use('/api', apiRoutes);

// Manejo de rutas inexistentes de la API
app.use('/api', (req, res) => {
    res.setHeader('Cache-Control', 'no-store');

    return res.status(404).json({
        errorMessage: "El recurso solicitado no existe."
    });
});

// ==================================================
// ARCHIVOS ESTÁTICOS
// ==================================================

app.use(express.static(
    path.join(__dirname, '..', 'public')
));

// ==================================================
// MANEJO CENTRALIZADO DE ERRORES
// ==================================================

app.use(errorHandler);

// Exportar la aplicación sin iniciar el servidor
module.exports = app;
