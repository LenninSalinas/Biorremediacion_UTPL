-- ================================================================
-- Migracion 003: Sesiones de autenticacion
-- ================================================================

BEGIN;

-- 1. Tabla tecnica de sesiones de autenticacion
CREATE TABLE public.sesiones_auth (

    token_hash TEXT PRIMARY KEY,

    id_usuario INTEGER NOT NULL,

    creada_en TIMESTAMPTZ NOT NULL
        DEFAULT CURRENT_TIMESTAMP,

    ultima_actividad_en TIMESTAMPTZ NOT NULL
        DEFAULT CURRENT_TIMESTAMP,

    expira_en TIMESTAMPTZ NOT NULL
        DEFAULT (CURRENT_TIMESTAMP + INTERVAL '8 hours'),

    revocada_en TIMESTAMPTZ,

    CONSTRAINT fk_auth_usuario
        FOREIGN KEY (id_usuario)
        REFERENCES public.usuarios(id_usuario)
        ON DELETE RESTRICT,

    CONSTRAINT chk_auth_token_hash
        CHECK (token_hash ~ '^[0-9a-f]{64}$'),

    CONSTRAINT chk_auth_expiracion
        CHECK (
            expira_en > creada_en
            AND expira_en <= creada_en + INTERVAL '8 hours'
        ),

    CONSTRAINT chk_auth_actividad
        CHECK (
            ultima_actividad_en >= creada_en
            AND ultima_actividad_en <= expira_en
        ),

    CONSTRAINT chk_auth_revocacion
        CHECK (
            revocada_en IS NULL
            OR revocada_en >= creada_en
        )
);

-- 2. Indice para consultar sesiones de un usuario
CREATE INDEX idx_auth_id_usuario
    ON public.sesiones_auth (id_usuario);

-- 3. Indice para localizar sesiones expiradas
CREATE INDEX idx_auth_expira_en
    ON public.sesiones_auth (expira_en);

-- 4. Habilitar seguridad a nivel de filas
ALTER TABLE public.sesiones_auth
    ENABLE ROW LEVEL SECURITY;

-- 5. Eliminar permisos predeterminados innecesarios
REVOKE ALL PRIVILEGES
    ON TABLE public.sesiones_auth
    FROM PUBLIC,
         anon,
         authenticated,
         service_role,
         biorremediacion_app;

-- 6. Permitir lectura y creacion al backend
GRANT SELECT, INSERT
    ON TABLE public.sesiones_auth
    TO biorremediacion_app;

-- 7. Restringir las columnas que pueden modificarse
GRANT UPDATE (
    ultima_actividad_en,
    revocada_en
)
    ON TABLE public.sesiones_auth
    TO biorremediacion_app;

-- 8. Politica de lectura
CREATE POLICY auth_backend_select
    ON public.sesiones_auth
    FOR SELECT
    TO biorremediacion_app
    USING (true);

-- 9. Politica de creacion
CREATE POLICY auth_backend_insert
    ON public.sesiones_auth
    FOR INSERT
    TO biorremediacion_app
    WITH CHECK (true);

-- 10. Politica de actualizacion
CREATE POLICY auth_backend_update
    ON public.sesiones_auth
    FOR UPDATE
    TO biorremediacion_app
    USING (true)
    WITH CHECK (true);

COMMIT;
