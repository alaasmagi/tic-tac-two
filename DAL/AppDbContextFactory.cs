using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DAL;

public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var contextOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(PostgresConnection.FromEnvironment())
            .Options;

        return new AppDbContext(contextOptions);
    }
}
