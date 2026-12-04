using CajaIsp.Api.Infrastructure;
using CajaIsp.Application;
using CajaIsp.Application.Common;
using CajaIsp.Infrastructure;
using CajaIsp.Infrastructure.Persistence;
using Microsoft.OpenApi;
using Serilog;

// Logger de arranque: captura errores antes de que se lea la configuración.
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Serilog: consola + archivo rotativo (logs/), configurado en appsettings.json → "Serilog".
    builder.Host.UseSerilog((context, services, config) => config
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithMachineName()
        .Enrich.WithEnvironmentName()
        .Enrich.WithThreadId()
        .Enrich.WithProperty("Application", "CajaIsp.Api"));

    builder.Services.AddControllers();
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "Caja ISP API",
            Version = "v1",
            Description = "API REST para la gestión de caja de un proveedor de internet (usuarios, cajas, turnos, clientes y contratos).",
        });
    });

    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()));

    var app = builder.Build();

    app.UseExceptionHandler();
    app.UseSerilogRequestLogging(o =>
        o.MessageTemplate = "HTTP {RequestMethod} {RequestPath} respondió {StatusCode} en {Elapsed:0.0} ms");

    if (app.Configuration.GetValue("Swagger:Enabled", app.Environment.IsDevelopment()))
    {
        app.UseSwagger();
        app.UseSwaggerUI(c => c.DocumentTitle = "Caja ISP API");
    }

    app.UseCors();
    app.UseAuthorization();
    app.MapControllers();

    if (app.Configuration.GetValue("Database:ApplyMigrationsOnStartup", false))
        await app.Services.MigrateDatabaseAsync();
    await app.Services.SeedUsersAsync();

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "La API terminó inesperadamente durante el arranque");
}
finally
{
    await Log.CloseAndFlushAsync();
}
