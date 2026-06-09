using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TicketSystem.Application.Common.Interfaces;
using TicketSystem.Domain.Entities;
using TicketSystem.Domain.Enums;

namespace TicketSystem.Infrastructure.Persistence;

public static class DbSeeder
{
    public const string AdminEmail = "admin@ticket.local";
    public const string AdminPassword = "Admin123!";
    public const string DemoEmail = "user@ticket.local";
    public const string DemoPassword = "User123!";

    public static async Task MigrateAndSeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        logger.LogInformation("Applying database migrations...");
        await db.Database.MigrateAsync(ct);

        if (!await db.Users.AnyAsync(ct))
        {
            db.Users.Add(new User
            {
                Email = AdminEmail,
                FullName = "Platform Admin",
                PasswordHash = hasher.Hash(AdminPassword),
                Role = UserRoles.Admin
            });
            db.Users.Add(new User
            {
                Email = DemoEmail,
                FullName = "Demo User",
                PasswordHash = hasher.Hash(DemoPassword),
                Role = UserRoles.User
            });
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Seeded admin and demo users.");
        }

        if (!await db.Events.AnyAsync(ct))
        {
            db.Events.Add(BuildEvent("Champions League Final", "The biggest night in club football.", "Wembley Stadium",
                DateTimeOffset.UtcNow.AddDays(20), sections: 3, rows: 6, perRow: 10, basePrice: 80m));
            db.Events.Add(BuildEvent("Taylor Swift - The Eras Tour", "An unforgettable live concert experience.", "SoFi Stadium",
                DateTimeOffset.UtcNow.AddDays(35), sections: 4, rows: 8, perRow: 12, basePrice: 120m));
            db.Events.Add(BuildEvent("Tech Conf 2026 Keynote", "Future of distributed systems and AI.", "Moscone Center",
                DateTimeOffset.UtcNow.AddDays(10), sections: 2, rows: 5, perRow: 8, basePrice: 40m));

            await db.SaveChangesAsync(ct);
            logger.LogInformation("Seeded sample events with seats.");
        }
    }

    private static Event BuildEvent(string name, string description, string venue, DateTimeOffset startsAt,
        int sections, int rows, int perRow, decimal basePrice)
    {
        var ev = new Event { Name = name, Description = description, Venue = venue, StartsAt = startsAt };
        for (var s = 1; s <= sections; s++)
        {
            var section = $"S{s}";
            for (var r = 1; r <= rows; r++)
            {
                var row = ((char)('A' + (r - 1))).ToString();
                for (var n = 1; n <= perRow; n++)
                {
                    ev.Seats.Add(new Seat
                    {
                        Section = section,
                        Row = row,
                        Number = n,
                        Price = basePrice + (s - 1) * 15m,
                        Status = SeatStatus.Available
                    });
                }
            }
        }
        return ev;
    }
}
