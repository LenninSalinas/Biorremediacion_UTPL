/**
 * Proteccion contra peticiones CSRF
 *
 * Las operaciones que modifican el estado de la aplicacion
 * deben incluir una cabecera personalizada
 */
function requireCsrfProtection(req, res, next) {

    const csrfHeader = req.get('X-CSRF-Protection');

    const fetchSite = req.get('Sec-Fetch-Site');

    // Rechazar peticiones sin la cabecera requerida
    // Cuando el navegador informa el origen de la peticion,
    // solamente se admite el mismo origen
    if (
        csrfHeader !== '1' ||
        (fetchSite && fetchSite !== 'same-origin')
    ) {

        res.setHeader('Cache-Control', 'no-store');

        return res.status(403).json({
            errorMessage: 'Peticion no autorizada.'
        });
    }

    return next();
}

module.exports = {
    requireCsrfProtection
};
