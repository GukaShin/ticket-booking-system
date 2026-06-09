using System.Text.Json.Serialization;
using OpenTelemetry.Metrics;
using Serilog;
using TicketSystem.Api.Common;
using TicketSystem.Api.Middleware;
using TicketSystem.Application;
using TicketSystem.Application.Common.Interfaces;
using TicketSystem.Application.Common.Metrics;
using TicketSystem.Infrastructure;
using TicketSystem.Infrastructure.Persistence;
using TicketSystem.Infrastructure.Realtime;

var builder = WebApplication.CreateBuilder(args);

const string CorsPolicy = "frontend";

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/ticketsystem-.log", rollingInterval: Serilog.RollingInterval.Day));

builder.AddServiceDefaults();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddJwtAuth(builder.Configuration);
builder.Services.AddSwaggerWithJwt();

builder.Services.AddCors(options => options.AddPolicy(CorsPolicy, policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
        ?? new[] { "http://localhost:5173", "http://localhost:3000" })
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

// Custom metrics meter + Prometheus scrape endpoint.
builder.Services.AddOpenTelemetry().WithMetrics(m => m
    .AddMeter(AppMetrics.MeterName)
    .AddPrometheusExporter());

var app = builder.Build();

// Apply migrations and seed reference data on startup.
await DbSeeder.MigrateAndSeedAsync(app.Services);

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseSerilogRequestLogging();
app.UseMiddleware<RequestCounterMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(CorsPolicy);

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<SeatHub>("/hubs/seats");
app.MapPrometheusScrapingEndpoint();
app.MapDefaultEndpoints();

app.Run();
