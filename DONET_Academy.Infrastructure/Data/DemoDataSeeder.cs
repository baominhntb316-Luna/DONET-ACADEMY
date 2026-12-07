namespace DONET_Academy.Infrastructure.Data;

// Compatibility entry point for older test harnesses; runtime gates demo data in DatabaseSeeder.
public static class DemoDataSeeder
{
    public static void Seed(ApplicationDbContext context)
    {
        ReferenceDataSeeder.Seed(context);
        DevDemoDataSeeder.Seed(context);
    }
}
