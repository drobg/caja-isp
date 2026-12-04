-- =============================================================================
-- sp_generate_turn_code
-- Genera el código de turno XX9999: prefijo = tipo de atención (AC, PS, CS, CF, CC)
-- + secuencia de 4 dígitos por tipo y por día (hora de Ecuador, UTC-5).
-- Atómico: el contador vive en dbo.turn_sequence y se incrementa con UPDLOCK/HOLDLOCK
-- dentro de una transacción, por lo que dos llamadas concurrentes nunca obtienen el mismo número.
--
-- Uso:
--   DECLARE @code VARCHAR(6);
--   EXEC dbo.sp_generate_turn_code @attentiontypeid = 'AC', @code = @code OUTPUT;
--   SELECT @code;  -- AC0001
-- =============================================================================
CREATE OR ALTER PROCEDURE dbo.sp_generate_turn_code
    @attentiontypeid VARCHAR(3),
    @code VARCHAR(6) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.attentiontype WHERE attentiontypeid = @attentiontypeid)
        THROW 50001, N'El tipo de atención no existe.', 1;

    IF @attentiontypeid NOT LIKE '[A-Z][A-Z]'
        THROW 50002, N'El tipo de atención debe tener 2 letras mayúsculas.', 1;

    DECLARE @today DATE = CAST(SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time' AS DATE);
    DECLARE @next INT;

    BEGIN TRANSACTION;

        UPDATE dbo.turn_sequence WITH (UPDLOCK, HOLDLOCK)
           SET @next = last_value = last_value + 1
         WHERE attentiontypeid = @attentiontypeid
           AND seq_date = @today;

        IF @@ROWCOUNT = 0
        BEGIN
            SET @next = 1;
            INSERT INTO dbo.turn_sequence (attentiontypeid, seq_date, last_value)
            VALUES (@attentiontypeid, @today, 1);
        END

        IF @next > 9999
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 50003, N'Se alcanzó el máximo de 9999 turnos diarios para este tipo de atención.', 1;
        END

    COMMIT TRANSACTION;

    SET @code = @attentiontypeid + RIGHT('0000' + CAST(@next AS VARCHAR(4)), 4);
END
