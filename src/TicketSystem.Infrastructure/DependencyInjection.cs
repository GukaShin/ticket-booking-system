using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using TicketSystem.Application.Common.Interfaces;
using TicketSystem.Application.Common.Settings;
using TicketSystem.Infrastructure.Background;
using TicketSystem.Infrastructure.Caching;
using TicketSystem.Infrastructure.Identity;
using TicketSystem.Infrastructure.Messaging;
using TicketSystem.Infrastructure.Messaging.Consumers;
using TicketSystem.Infrastructure.Persistence;
using TicketSystem.Infrastructure.Realtime;

namespace TicketSystem.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        bool registerConsumers = false,
        bool runSweeper = false)
    {
        var postgres = configuration.GetConnectionString("ticketdb")
            ?? "Host=localhost;Port=5432;Database=ticketdb;Username=postgres;Password=postgres";
        var redisConn = configuration.GetConnectionString("redis") ?? "localhost:6379";
        var rabbit = configuration.GetConnectionString("messaging") ?? "amqp://guest:guest@localhost:5672";

        // Options
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<ReservationOptions>(configuration.GetSection(ReservationOptions.SectionName));
        services.Configure<PaymentOptions>(configuration.GetSection(PaymentOptions.SectionName));

        // EF Core / PostgreSQL
        services.AddDbContext<ApplicationDbContext>(opt => opt.UseNpgsql(postgres));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<ISeatRepository, SeatRepository>();

        // Identity
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();

        // Redis (resilient connect so the app can start before Redis is fully ready)
        var redisOptions = ConfigurationOptions.Parse(redisConn);
        redisOptions.AbortOnConnectFail = false;
        var multiplexer = ConnectionMultiplexer.Connect(redisOptions);
        services.AddSingleton<IConnectionMultiplexer>(multiplexer);
        services.AddSingleton<ICacheService, RedisCacheService>();
        services.AddSingleton<IDistributedLock, RedisDistributedLock>();
        services.AddSingleton<IRequestCounter, RedisRequestCounter>();

        // SignalR + Redis backplane (works across API and Worker instances)
        services.AddSignalR()
            .AddJsonProtocol(o => o.PayloadSerializerOptions.Converters.Add(
                new System.Text.Json.Serialization.JsonStringEnumConverter()))
            .AddStackExchangeRedis(redisConn, o => o.Configuration.ChannelPrefix = RedisChannel.Literal("ticketsystem"));
        services.AddScoped<ISeatNotifier, SeatNotifier>();

        // Messaging (RabbitMQ via MassTransit)
        services.AddMassTransit(x =>
        {
            if (registerConsumers)
                x.AddConsumer<PaymentRequestedConsumer>();

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(new Uri(rabbit));
                if (registerConsumers)
                    cfg.ConfigureEndpoints(context);
            });
        });
        services.AddScoped<IMessageBus, MassTransitMessageBus>();

        if (runSweeper)
            services.AddHostedService<ReservationSweeper>();

        return services;
    }
}
