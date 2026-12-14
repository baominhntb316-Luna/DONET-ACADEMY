using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DONET_Academy.Infrastructure.Data;

public sealed class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        // Design-time schema operations must not start the web host or its seeders.
        var postgres = args.Contains("--postgres");
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? (postgres ? "Host=localhost;Database=donet_academy" : @"Server=(localdb)\MSSQLLocalDB;Database=DONET_Academy_V2_DB;Trusted_Connection=True;TrustServerCertificate=True");
        var options = new DbContextOptionsBuilder<ApplicationDbContext>();
        if (postgres)
            PostgresDatabase.Configure(options, connection);
        else
            options.UseSqlServer(connection);
        return new ApplicationDbContext(options.Options);
    }
}
