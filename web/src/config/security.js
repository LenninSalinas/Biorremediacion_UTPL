
/**
 * Configuración general de seguridad de Express.
 * Centraliza las medidas de protección HTTP.
 */
function configureSecurity(app) {

    // No confiar en proxies por defecto.
    app.set('trust proxy', process.env.VERCEL === '1' ? 1 : false);

    // Ocultar información sobre la tecnología del servidor.
    app.disable('x-powered-by');

    // Cabeceras de seguridad HTTP.
    app.use((req, res, next) => {

        res.setHeader(
            'X-Content-Type-Options',
            'nosniff'
        );

        res.setHeader(
            'X-Frame-Options',
            'DENY'
        );

        res.setHeader(
            'Referrer-Policy',
            'strict-origin-when-cross-origin'
        );

        next();
    });
}

module.exports = configureSecurity;
