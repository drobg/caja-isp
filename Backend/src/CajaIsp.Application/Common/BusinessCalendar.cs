namespace CajaIsp.Application.Common;

/// <summary>
/// Día de negocio en hora de Ecuador (UTC-5 fijo, sin horario de verano), igual que los SPs.
/// Se usa un desfase fijo en vez de TimeZoneInfo para no depender de ICU/tzdata en el contenedor.
/// </summary>
public static class BusinessCalendar
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(-5);

    public static DateOnly Today(TimeProvider time) => DateOnly.FromDateTime(time.GetUtcNow().ToOffset(Offset).DateTime);

    /// <summary>Rango UTC [desde, hasta) del día de negocio indicado.</summary>
    public static (DateTime FromUtc, DateTime ToUtc) DayRangeUtc(DateOnly day)
    {
        var from = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), Offset).UtcDateTime;
        return (from, from.AddDays(1));
    }
}
