/**
 * Middleware centralizado para el manejo de errores
 * Evita exponer información interna del servidor
 */
function errorHandler(err, req, res, next) {

    // Delegar si la respuesta ya comenzó a enviarse
    if (res.headersSent) {
        return next(err);
    }

    res.setHeader('Cache-Control', 'no-store');

    // JSON malformado
    if (err.type === 'entity.parse.failed') {
        return res.status(400).json({
            errorMessage: "El formato JSON de la petición es inválido."
        });
    }

    // Petición demasiado grande
    if (err.type === 'entity.too.large') {
        return res.status(413).json({
            errorMessage: "La petición supera el tamaño máximo permitido."
        });
    }

    // Formato o codificación no compatible
    if (
        err.type === 'charset.unsupported' ||
        err.type === 'encoding.unsupported'
    ) {
        return res.status(415).json({
            errorMessage: "El formato de la petición no es compatible."
        });
    }

    // Errores de cliente no contemplados anteriormente
    if (
        Number.isInteger(err.status) &&
        err.status >= 400 &&
        err.status < 500
    ) {
        return res.status(err.status).json({
            errorMessage: "No se pudo procesar la petición."
        });
    }

    // Registrar errores internos sin exponer datos sensibles
    console.error('[ERROR INTERNO]', {
        name: err.name,
        method: req.method
    });

    return res.status(500).json({
        errorMessage: "Ha ocurrido un error interno en el servidor."
    });
}

module.exports = {
    errorHandler
};
