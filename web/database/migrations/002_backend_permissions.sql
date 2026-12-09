-- ==================================================
-- SIMULADOR DE BIORREMEDIACION - UTPL
-- Migracion 002: Permisos del backend
-- ==================================================

BEGIN;

-- 1. Crear un rol exclusivo para el backend
-- La contraseña se configurara por separado

CREATE ROLE biorremediacion_app
    NOLOGIN
    NOCREATEDB
    NOCREATEROLE
    NOINHERIT;

-- 2. Permitir la conexion a la base de datos

GRANT CONNECT ON DATABASE postgres
    TO biorremediacion_app;

GRANT USAGE ON SCHEMA public
    TO biorremediacion_app;

-- 3. Restringir el acceso publico a nuestras tablas

REVOKE ALL PRIVILEGES
    ON public.usuarios, public.sesiones_simulador
    FROM PUBLIC, anon, authenticated;

-- 4. Conceder los permisos necesarios al backend

GRANT SELECT, INSERT, UPDATE
    ON public.usuarios
    TO biorremediacion_app;

GRANT SELECT, INSERT, UPDATE
    ON public.sesiones_simulador
    TO biorremediacion_app;

-- 5. Permitir el uso de identificadores automaticos

GRANT USAGE
    ON SEQUENCE public.usuarios_id_usuario_seq
    TO biorremediacion_app;

GRANT USAGE
    ON SEQUENCE public.sesiones_simulador_id_sesion_seq
    TO biorremediacion_app;

-- 6. Politicas RLS exclusivas para el backend

CREATE POLICY backend_usuarios_select
    ON public.usuarios
    FOR SELECT
    TO biorremediacion_app
    USING (true);

CREATE POLICY backend_usuarios_insert
    ON public.usuarios
    FOR INSERT
    TO biorremediacion_app
    WITH CHECK (true);

CREATE POLICY backend_usuarios_update
    ON public.usuarios
    FOR UPDATE
    TO biorremediacion_app
    USING (true)
    WITH CHECK (true);

CREATE POLICY backend_sesiones_select
    ON public.sesiones_simulador
    FOR SELECT
    TO biorremediacion_app
    USING (true);

CREATE POLICY backend_sesiones_insert
    ON public.sesiones_simulador
    FOR INSERT
    TO biorremediacion_app
    WITH CHECK (true);

CREATE POLICY backend_sesiones_update
    ON public.sesiones_simulador
    FOR UPDATE
    TO biorremediacion_app
    USING (true)
    WITH CHECK (true);

COMMIT;
