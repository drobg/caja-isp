-- =============================================================================
-- fn_turns_attended_today
-- Total de turnos atendidos HOY (hora de Ecuador) según el rol del usuario:
--   CAJERO -> turnos que él atendió
--   GESTOR -> turnos que él asignó a cajas/cajeros y ya fueron atendidos
--   ADMIN  -> total de turnos atendidos
-- Uso: SELECT dbo.fn_turns_attended_today(3, 'CAJERO');
-- =============================================================================
CREATE OR ALTER FUNCTION dbo.fn_turns_attended_today
(
    @userid INT,
    @role   VARCHAR(20)
)
RETURNS INT
AS
BEGIN
    DECLARE @today DATE = CAST(SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time' AS DATE);
    -- Límites del día local expresados en UTC (las fechas se guardan en UTC).
    DECLARE @fromUtc DATETIME2 = CAST(CAST(@today AS DATETIME2) AT TIME ZONE 'SA Pacific Standard Time' AT TIME ZONE 'UTC' AS DATETIME2);
    DECLARE @toUtc   DATETIME2 = DATEADD(DAY, 1, @fromUtc);
    DECLARE @total INT;

    SELECT @total = COUNT(*)
      FROM dbo.turn t
     WHERE t.is_deleted = 0
       AND t.status = 'ATE'
       AND t.attended_at >= @fromUtc
       AND t.attended_at <  @toUtc
       AND (
             (@role = 'CAJERO' AND t.attended_by  = @userid)
          OR (@role = 'GESTOR' AND t.usergestorid = @userid)
          OR (@role = 'ADMIN')
           );

    RETURN ISNULL(@total, 0);
END
