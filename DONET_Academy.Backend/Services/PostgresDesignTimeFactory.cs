using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Design;

namespace DONET_Academy.Backend.Services;

public sealed class PostgresDesignTimeFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args) =>
        new ApplicationDbContextFactory().CreateDbContext(args);
}
