using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace NeyeIhtiyacVar.Api.Infrastructure;

public sealed class AppDbContextDesignTimeFactory
    : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>();

        options.UseNpgsql(
            "Host=127.0.0.1;Port=1;Database=design_time_only;Username=design_time_only;Timeout=2");

        return new AppDbContext(options.Options);
    }
}
