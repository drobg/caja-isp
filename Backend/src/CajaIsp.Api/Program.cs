using CajaIsp.Api.Infrastructure;
using CajaIsp.Application;
using CajaIsp.Application.Common;
using CajaIsp.Infrastructure;
using CajaIsp.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;
using Serilog;
using Serilog.Events;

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

    builder.Services.AddControllers().ConfigureApiBehaviorOptions(o =>
        // 400 automático de [ApiController] (JSON mal formado, tipos incorrectos, body vacío):
        // mismo formato y textos en español que el resto de errores.
        o.InvalidModelStateResponseFactory = context =>
        {
            var problem = new ValidationProblemDetails(context.ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Datos inválidos",
                Detail = "La solicitud tiene un formato inválido o campos con un tipo incorrecto.",
                Instance = context.HttpContext.Request.Path,
            };
            problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
            return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
        });
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

    builder.Services.AddApplication(builder.Configuration);
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddJwtAuthentication();

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "Caja ISP API",
            Version = "v1",
            Description = "API REST para la gestión de caja de un proveedor de internet (usuarios, cajas, turnos, clientes y contratos).",
        });
        c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWE",
            Description = "Token obtenido en POST /api/auth/login (JWT firmado y cifrado). Pegue solo el token, sin 'Bearer'.",
        });
        c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = [],
        });
    });

    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()));

    var app = builder.Build();

    // Request logging va POR FUERA del manejador de excepciones: así ve la respuesta final (401, 423, 400...)
    // y no la excepción en tránsito. Si fuera al revés, cada error de negocio (login fallido incluido)
    // se registraría como Error con stack trace y estado 500.
    app.UseSerilogRequestLogging(o =>
    {
        o.MessageTemplate = "HTTP {RequestMethod} {RequestPath} respondió {StatusCode} en {Elapsed:0.0} ms";
        o.GetLevel = (http, _, ex) =>
            ex is not null || http.Response.StatusCode >= 500 ? LogEventLevel.Error : LogEventLevel.Information;
    });
    // Las excepciones resueltas por GlobalExceptionHandler no generan log propio del middleware (.NET 10);
    // el handler decide: Warning sin stack trace para negocio/validación/autenticación, Error solo para fallos inesperados.
    app.UseExceptionHandler();
    // Respuestas de error sin cuerpo (404 ruta inexistente, 405 método no permitido...) → ProblemDetails.
    app.UseStatusCodePages();

    if (app.Configuration.GetValue("Swagger:Enabled", app.Environment.IsDevelopment()))
    {
        app.UseSwagger();
        app.UseSwaggerUI(c => c.DocumentTitle = "Caja ISP API");
    }

    app.UseCors();
    app.UseAuthentication();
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
