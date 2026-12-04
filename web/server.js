
const { PORT } = require('./src/config/env');
const app = require('./src/app');

// Iniciar el servidor cuando se ejecuta directamente
if (require.main === module) {
    app.listen(PORT, '0.0.0.0', () => {
        console.log(
            `Servidor ejecutándose en el puerto ${PORT}`
        );
    });
}

// Exportar la aplicación para integraciones y despliegues
module.exports = app;
