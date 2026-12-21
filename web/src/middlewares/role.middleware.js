/**
 * Comprueba si el usuario autenticado posee
 * alguno de los roles autorizados para una ruta
 *
 * Debe ejecutarse despues de requireAuth
 *
 * @param {...string} allowedRoles
 */
function requireRole(...allowedRoles) {

    // Detectar errores de configuracion de las rutas
    if (
        allowedRoles.length === 0 ||
        allowedRoles.some(role =>
            typeof role !== 'string' ||
            !role.trim() ||
            role !== role.trim()
        )
    ) {
        throw new TypeError(
            'Debe especificarse al menos un rol valido.'
        );
    }

    const roles = new Set(allowedRoles);

    return function roleMiddleware(req, res, next) {

        res.setHeader('Cache-Control', 'no-store');

        // No existe una sesion autenticada
        if (!req.auth) {

            return res.status(401).json({
                errorMessage: 'Sesion no valida o expirada.'
            });
        }

        // El rol procede exclusivamente de la sesion
        const userRole = req.auth.role;

        // Denegar el acceso si el rol no esta autorizado
        if (
            typeof userRole !== 'string' ||
            !roles.has(userRole)
        ) {

            return res.status(403).json({
                errorMessage: 'No tiene permisos para acceder a este recurso.'
            });
        }

        return next();
    };
}

module.exports = {
    requireRole
};
