using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TicketSystem.Infrastructure.Persistence;

/// <summary>
/// Enables EF Core CLI tooling (migrations) without booting the full application host.
/// </summary>
public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__ticketdb")
            ?? "Host=localhost;Port=5432;Database=ticketdb;Username=postgres;Password=postgres";

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connection)
            .Options;

        return new ApplicationDbContext(options);
    }
}
