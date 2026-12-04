using System.Reflection;

namespace CajaIsp.Infrastructure.Persistence;

/// <summary>
/// Lee los scripts de <c>Backend/Database/*.sql</c> (embebidos en el ensamblado) para que las
/// migraciones ejecuten exactamente el mismo texto que se entrega como script.
/// </summary>
public static class DatabaseScripts
{
    public const string GenerateTurnCode = "01_sp_generate_turn_code.sql";
    public const string TurnsAttendedToday = "02_fn_turns_attended_today.sql";
    public const string DashboardIndicators = "03_sp_dashboard_indicators.sql";

    public static string Read(string fileName)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resource = assembly.GetManifestResourceNames().SingleOrDefault(n => n.EndsWith("." + fileName, StringComparison.Ordinal))
            ?? throw new InvalidOperationException($"Script SQL embebido no encontrado: {fileName}");
        using var stream = assembly.GetManifestResourceStream(resource)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
