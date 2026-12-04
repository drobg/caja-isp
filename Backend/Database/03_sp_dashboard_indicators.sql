-- =============================================================================
-- sp_dashboard_indicators
-- Indicadores del dashboard del administrador en un único result set
-- (category, indicator, value) para consumirlo fácilmente desde EF / el frontend.
--   USUARIOS  : estado actual (activos, inactivos, bloqueados, pendientes, sesión activa/inactiva)
--   ROLES     : usuarios por rol
--   CAJAS     : estado actual de cajas (activas, inactivas, en operación, sin cajero)
--   PERIODO   : actividad entre @from y @to (fechas locales, inclusivas)
--   CAJA      : turnos atendidos por caja en el periodo
--   CAJERO    : turnos atendidos por cajero en el periodo
--   GESTOR    : turnos asignados por gestor en el periodo
-- Uso: EXEC dbo.sp_dashboard_indicators @from = '2026-12-01', @to = '2026-12-31';
-- =============================================================================
CREATE OR ALTER PROCEDURE dbo.sp_dashboard_indicators
    @from DATE = NULL,
    @to   DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @today DATE = CAST(SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time' AS DATE);
    SET @from = ISNULL(@from, @today);
    SET @to   = ISNULL(@to, @today);
    IF @to < @from
        THROW 50010, N'La fecha hasta debe ser mayor o igual a la fecha desde.', 1;

    DECLARE @fromUtc DATETIME2 = CAST(CAST(@from AS DATETIME2) AT TIME ZONE 'SA Pacific Standard Time' AT TIME ZONE 'UTC' AS DATETIME2);
    DECLARE @toUtc   DATETIME2 = CAST(CAST(DATEADD(DAY, 1, @to) AS DATETIME2) AT TIME ZONE 'SA Pacific Standard Time' AT TIME ZONE 'UTC' AS DATETIME2);

    DECLARE @result TABLE (category VARCHAR(20), indicator NVARCHAR(100), value DECIMAL(18, 2), sort INT IDENTITY(1, 1));

    -- USUARIOS (estado actual, sin contar eliminados)
    INSERT INTO @result (category, indicator, value)
    SELECT 'USUARIOS', N'Total', COUNT(*) FROM dbo.[user] WHERE is_deleted = 0
    UNION ALL SELECT 'USUARIOS', N'Activos',     COUNT(*) FROM dbo.[user] WHERE is_deleted = 0 AND userstatus_statusid = 'ACT'
    UNION ALL SELECT 'USUARIOS', N'Inactivos',   COUNT(*) FROM dbo.[user] WHERE is_deleted = 0 AND userstatus_statusid = 'INA'
    UNION ALL SELECT 'USUARIOS', N'Bloqueados',  COUNT(*) FROM dbo.[user] WHERE is_deleted = 0 AND userstatus_statusid = 'BLO'
    UNION ALL SELECT 'USUARIOS', N'Pendientes de aprobación', COUNT(*) FROM dbo.[user] WHERE is_deleted = 0 AND userstatus_statusid = 'PEN'
    UNION ALL SELECT 'USUARIOS', N'Con sesión activa', COUNT(*) FROM dbo.[user] WHERE is_deleted = 0 AND is_session_active = 1
    UNION ALL SELECT 'USUARIOS', N'Sin sesión activa', COUNT(*) FROM dbo.[user] WHERE is_deleted = 0 AND is_session_active = 0
    UNION ALL SELECT 'USUARIOS', N'Creados en el periodo', COUNT(*) FROM dbo.[user] WHERE is_deleted = 0 AND creationdate >= @fromUtc AND creationdate < @toUtc;

    -- ROLES
    INSERT INTO @result (category, indicator, value)
    SELECT 'ROLES', r.rolname, COUNT(u.userid)
      FROM dbo.rol r
      LEFT JOIN dbo.[user] u ON u.rol_rolid = r.rolid AND u.is_deleted = 0
     WHERE r.rolname <> 'CLIENTE'
     GROUP BY r.rolid, r.rolname
     ORDER BY r.rolid;

    -- CAJAS (estado actual)
    INSERT INTO @result (category, indicator, value)
    SELECT 'CAJAS', N'Total', COUNT(*) FROM dbo.cash WHERE is_deleted = 0
    UNION ALL SELECT 'CAJAS', N'Activas',   COUNT(*) FROM dbo.cash WHERE is_deleted = 0 AND active = 1
    UNION ALL SELECT 'CAJAS', N'Inactivas', COUNT(*) FROM dbo.cash WHERE is_deleted = 0 AND active = 0
    UNION ALL SELECT 'CAJAS', N'En operación', COUNT(*) FROM dbo.cash_session s JOIN dbo.cash c ON c.cashid = s.cash_cashid AND c.is_deleted = 0 WHERE s.closed_at IS NULL
    UNION ALL SELECT 'CAJAS', N'Sin cajero asignado', COUNT(*) FROM dbo.cash c
              WHERE c.is_deleted = 0 AND NOT EXISTS (SELECT 1 FROM dbo.usercash uc WHERE uc.cash_cashid = c.cashid AND uc.is_deleted = 0);

    -- PERIODO
    INSERT INTO @result (category, indicator, value)
    SELECT 'PERIODO', N'Turnos asignados',  COUNT(*) FROM dbo.turn WHERE is_deleted = 0 AND [date] >= @fromUtc AND [date] < @toUtc
    UNION ALL SELECT 'PERIODO', N'Turnos atendidos', COUNT(*) FROM dbo.turn WHERE is_deleted = 0 AND status = 'ATE' AND attended_at >= @fromUtc AND attended_at < @toUtc
    UNION ALL SELECT 'PERIODO', N'Turnos pendientes', COUNT(*) FROM dbo.turn WHERE is_deleted = 0 AND status IN ('PEN', 'LLA') AND [date] >= @fromUtc AND [date] < @toUtc
    -- Un contrato REN puede cancelarse luego (pasa a CAN), así que el estado actual no sirve para saber su origen.
    -- SUS es un estado final y cada cambio de servicio genera exactamente uno: el contrato sustituido se actualiza
    -- a SUS en el mismo guardado en que se crea el REN. Por eso:
    --   cambios de servicio = contratos SUS actualizados en el periodo
    --   contratos nuevos    = contratos creados en el periodo - renovaciones creadas en el periodo (= cambios)
    UNION ALL SELECT 'PERIODO', N'Contratos nuevos',
              (SELECT COUNT(*) FROM dbo.contract WHERE is_deleted = 0 AND created_at >= @fromUtc AND created_at < @toUtc)
            - (SELECT COUNT(*) FROM dbo.contract WHERE is_deleted = 0 AND statuscontract_statusid = 'SUS' AND updated_at >= @fromUtc AND updated_at < @toUtc)
    UNION ALL SELECT 'PERIODO', N'Cambios de servicio', COUNT(*) FROM dbo.contract WHERE is_deleted = 0 AND statuscontract_statusid = 'SUS' AND updated_at >= @fromUtc AND updated_at < @toUtc
    UNION ALL SELECT 'PERIODO', N'Contratos cancelados', COUNT(*) FROM dbo.contract WHERE is_deleted = 0 AND statuscontract_statusid = 'CAN' AND enddate >= @fromUtc AND enddate < @toUtc
    UNION ALL SELECT 'PERIODO', N'Pagos registrados', COUNT(*) FROM dbo.payments WHERE is_deleted = 0 AND paymentdate >= @fromUtc AND paymentdate < @toUtc
    UNION ALL SELECT 'PERIODO', N'Monto recaudado', ISNULL(SUM(amount), 0) FROM dbo.payments WHERE is_deleted = 0 AND paymentdate >= @fromUtc AND paymentdate < @toUtc;

    -- CAJA: turnos atendidos por caja
    INSERT INTO @result (category, indicator, value)
    SELECT 'CAJA', c.cashdescription,
           (SELECT COUNT(*) FROM dbo.turn t
             WHERE t.cash_cashid = c.cashid AND t.is_deleted = 0 AND t.status = 'ATE'
               AND t.attended_at >= @fromUtc AND t.attended_at < @toUtc)
      FROM dbo.cash c
     WHERE c.is_deleted = 0
     ORDER BY c.cashid;

    -- CAJERO: turnos atendidos por cajero
    INSERT INTO @result (category, indicator, value)
    SELECT 'CAJERO', u.username,
           (SELECT COUNT(*) FROM dbo.turn t
             WHERE t.attended_by = u.userid AND t.is_deleted = 0 AND t.status = 'ATE'
               AND t.attended_at >= @fromUtc AND t.attended_at < @toUtc)
      FROM dbo.[user] u
      JOIN dbo.rol r ON r.rolid = u.rol_rolid AND r.rolname = 'CAJERO'
     WHERE u.is_deleted = 0
     ORDER BY u.username;

    -- GESTOR: turnos asignados por gestor
    INSERT INTO @result (category, indicator, value)
    SELECT 'GESTOR', u.username,
           (SELECT COUNT(*) FROM dbo.turn t
             WHERE t.usergestorid = u.userid AND t.is_deleted = 0
               AND t.[date] >= @fromUtc AND t.[date] < @toUtc)
      FROM dbo.[user] u
      JOIN dbo.rol r ON r.rolid = u.rol_rolid AND r.rolname = 'GESTOR'
     WHERE u.is_deleted = 0
     ORDER BY u.username;

    SELECT category, indicator, value FROM @result ORDER BY sort;
END
