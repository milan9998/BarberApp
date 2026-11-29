using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Hair.Infrastructure.Context;

public class ConnDbContextFactory : IDesignTimeDbContextFactory<ConnDbContext>
{
    public ConnDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Set ConnectionStrings__DefaultConnection before running EF commands.");

        var optionsBuilder = new DbContextOptionsBuilder<ConnDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new ConnDbContext(optionsBuilder.Options);
    }
}
