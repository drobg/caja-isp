using CajaIsp.Domain.Entities;

namespace CajaIsp.Domain.Repositories;

/// <summary>Filtro de turnos. <c>FromUtc/ToUtc</c>: rango de <c>turn.date</c> (el día de negocio ya convertido a UTC).</summary>
public sealed record TurnFilter(
    int Skip,
    int Take,
    DateTime? FromUtc,
    DateTime? ToUtc,
    int? CashId,
    string? Status,
    string? AttentionTypeId,
    int? GestorUserId);

public interface ITurnRepository
{
    /// <summary>Turno con su caja y tipo de atención.</summary>
    Task<Turn?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<(IReadOnlyList<Turn> Items, int Total)> SearchAsync(TurnFilter filter, CancellationToken ct = default);

    /// <summary>Cola de una caja: turnos pendientes o llamados, en orden de llegada.</summary>
    Task<IReadOnlyList<Turn>> GetQueueAsync(int cashId, CancellationToken ct = default);

    /// <summary>Ejecuta <c>sp_generate_turn_code</c>: código XX9999 atómico por tipo de atención y día.</summary>
    Task<string> GenerateCodeAsync(string attentionTypeId, CancellationToken ct = default);

    void Add(Turn turn);
    void AddAttention(Attention attention);
}
