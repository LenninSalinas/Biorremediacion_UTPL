/**
 * Middleware de limitación de peticiones de autenticación
 * Protege contra intentos repetidos de inicio de sesión
 */

const MAX_INTENTOS = 10;
const VENTANA_MS = 15 * 60 * 1000;

const intentos = new Map();

/**
 * Controla las peticiones de autenticación por IP
 */
function loginRateLimit(req, res, next) {
    const ip = req.ip;
    const ahora = Date.now();

    let registro = intentos.get(ip);

    // Crear o renovar la ventana de tiempo
    if (!registro || ahora - registro.inicio >= VENTANA_MS) {
        registro = {
            inicio: ahora,
            cantidad: 0
        };

        intentos.set(ip, registro);
    }

    // Bloquear cuando se alcanza el límite
    if (registro.cantidad >= MAX_INTENTOS) {
        const segundosRestantes = Math.ceil(
            (registro.inicio + VENTANA_MS - ahora) / 1000
        );

        res.setHeader('Retry-After', segundosRestantes);
        res.setHeader('Cache-Control', 'no-store');

        return res.status(429).json({
            errorMessage:
                "Demasiados intentos. Espera unos minutos e inténtalo de nuevo."
        });
    }

    registro.cantidad++;

    // Permitir que la petición llegue al controlador
    return next();
}

// Limpiar registros expirados
setInterval(() => {
    const ahora = Date.now();

    for (const [ip, registro] of intentos) {
        if (ahora - registro.inicio >= VENTANA_MS) {
            intentos.delete(ip);
        }
    }
}, VENTANA_MS).unref();

module.exports = {
    loginRateLimit
};
