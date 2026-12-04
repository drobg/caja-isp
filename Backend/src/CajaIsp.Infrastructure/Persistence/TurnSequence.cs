namespace CajaIsp.Infrastructure.Persistence;

/// <summary>
/// Tabla técnica <c>turn_sequence</c>: último número emitido por tipo de atención y día (hora de Ecuador).
/// Solo la usa el SP <c>sp_generate_turn_code</c>; no es parte del dominio.
/// </summary>
public class TurnSequence
{
    public string AttentionTypeId { get; set; } = null!;
    public DateOnly SequenceDate { get; set; }
    public int LastValue { get; set; }
}
