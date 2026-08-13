using AssignmentSystem.Api.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AssignmentSystem.Api.Data;

/// <summary>
/// Used only by the `dotnet ef` tooling. Having this means migrations can be created and
/// inspected without booting the whole web host (and therefore without a JWT key or a
/// reachable database), which keeps `dotnet ef migrations add` working on a clean checkout.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        DotEnv.Load(Path.Combine(Directory.GetCurrentDirectory(), ".env"));
        DotEnv.Load(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", ".env"));

        var raw = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? Environment.GetEnvironmentVariable("DATABASE_URL")
            // Placeholder: `migrations add` only needs the provider, never a live connection.
            ?? "Host=localhost;Port=5432;Database=assignment_system;Username=postgres;Password=postgres";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionStringHelper.Normalize(raw))
            .Options;

        return new AppDbContext(options);
    }
}
