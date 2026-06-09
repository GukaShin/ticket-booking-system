using OpenTelemetry.Metrics;
using Serilog;
using TicketSystem.Application;
using TicketSystem.Application.Common.Metrics;
using TicketSystem.Infrastructure;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSerilog((services, configuration) => configuration
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console());

builder.AddServiceDefaults();

builder.Services.AddApplication();
// The Worker hosts the payment consumers and the reservation-expiry sweeper.
builder.Services.AddInfrastructure(builder.Configuration, registerConsumers: true, runSweeper: true);

builder.Services.AddOpenTelemetry().WithMetrics(m => m.AddMeter(AppMetrics.MeterName));

var host = builder.Build();
host.Run();
