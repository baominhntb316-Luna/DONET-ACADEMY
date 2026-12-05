using System.Text.RegularExpressions;
using DONET_Academy.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

var sqlServer = Environment.GetEnvironmentVariable("P3_TEST_SQL_SERVER") ?? @"(localdb)\MSSQLLocalDB";
var dbName = "DONET_P3_" + Guid.NewGuid().ToString("N");
var cs = new SqlConnectionStringBuilder { DataSource = sqlServer, InitialCatalog = dbName,
    IntegratedSecurity = true, TrustServerCertificate = true, ConnectTimeout = 30 };
var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(cs.ConnectionString).Options;

await using (var db = new ApplicationDbContext(options))
{
    var shadow = db.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys())
        .SelectMany(fk => fk.Properties.Where(p => p.IsShadowProperty()).Select(p => fk.DeclaringEntityType.Name + "." + p.Name))
        .Distinct().ToArray();
    Check(shadow.Length == 0, "Shadow FK: " + string.Join(", ", shadow));
    Check(db.Model.GetEntityTypes().Count() == 64, "Expected 64 application entities");
    Check(db.Database.GetMigrations().Any(), "Initial migration missing");
    await db.Database.MigrateAsync();
    await db.Database.MigrateAsync();
    Check(!(await db.Database.GetPendingMigrationsAsync()).Any(), "Pending migrations");
    Console.WriteLine("PASS actual SQL Server migration and repeated migration");
    await using var tx = await db.Database.BeginTransactionAsync();
    ReferenceDataSeeder.Seed(db);
    Check(!db.TaiKhoans.Any() && !db.ViTiens.Any(), "Reference seed must not create demo accounts or wallets");
    DevDemoDataSeeder.Seed(db);
    await tx.CommitAsync();
}

await using (var db = new ApplicationDbContext(options))
{
    var counts = new[] {db.KhoiLops.Count(), db.MonHocs.Count(), db.ToHopMons.Count(), db.TaiKhoans.Count(),
        db.ViTiens.Count(), db.KhoaHocTriThucs.Count(), db.BoDes.Count(), db.MauNhiemVus.Count(), db.NhiemVuNgays.Count()};
    await using (var tx = await db.Database.BeginTransactionAsync())
    {
        ReferenceDataSeeder.Seed(db);
        DevDemoDataSeeder.Seed(db);
        await tx.CommitAsync();
    }
    Check(counts.SequenceEqual(new[] {db.KhoiLops.Count(), db.MonHocs.Count(), db.ToHopMons.Count(), db.TaiKhoans.Count(),
        db.ViTiens.Count(), db.KhoaHocTriThucs.Count(), db.BoDes.Count(), db.MauNhiemVus.Count(), db.NhiemVuNgays.Count()}),
        "Seeder duplicated data");
    Check(db.ToHopMons.Count() >= 4 && db.MonHocs.Count() >= 6, "Missing reference data");
    Check(db.BoDes.Any(x => x.DaXuatBan && x.PublishedPaper != null), "Demo exam lacks snapshot");
    Check(db.MauNhiemVus.Where(x => x.Condition != null).Select(x => x.Condition).Distinct().Count() == 4, "Missing mission types");
    Console.WriteLine("PASS reference-only seed, demo seed, idempotence and persisted data");
    await db.Database.OpenConnectionAsync();
    await using var cmd = db.Database.GetDbConnection().CreateCommand();
    cmd.CommandText = "SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped=0";
    Check(Convert.ToInt32(await cmd.ExecuteScalarAsync()) == 65, "Expected 65 physical tables including migration history");
    cmd.CommandText = "SELECT COUNT(*) FROM sys.foreign_keys WHERE is_disabled=1 OR is_not_trusted=1";
    Check(Convert.ToInt32(await cmd.ExecuteScalarAsync()) == 0, "Untrusted/disabled FK");
    await db.Database.CloseConnectionAsync();
    Console.WriteLine("PASS 65 physical tables and enabled trusted foreign keys");
}

await using (var a = new ApplicationDbContext(options))
await using (var b = new ApplicationDbContext(options))
{
    var first = await a.ViTiens.OrderBy(x => x.MaViTien).FirstAsync();
    var second = await b.ViTiens.SingleAsync(x => x.MaViTien == first.MaViTien);
    Check(first.RowVersion?.Length == 8, "SQL Server did not generate rowversion");
    first.SoDuKhaDung += 1;
    await a.SaveChangesAsync();
    second.SoDuKhaDung += 2;
    try { await b.SaveChangesAsync(); throw new InvalidOperationException("Stale wallet write was accepted"); }
    catch (DbUpdateConcurrencyException) { Console.WriteLine("PASS stale wallet write rejected by SQL rowversion"); }
}

// Verify the distributable SQL independently, twice, on a separate fresh database.
if (args.Length != 1) throw new ArgumentException("Supply path to generated idempotent SQL script.");
var script = await File.ReadAllTextAsync(args[0]);
var target = "DONET_P3_Script_" + Guid.NewGuid().ToString("N");
cs.InitialCatalog = "master";
await using (var master = new SqlConnection(cs.ConnectionString))
{
    await master.OpenAsync();
    await using var cmd = master.CreateCommand();
    cmd.CommandText = "CREATE DATABASE [" + target + "]";
    await cmd.ExecuteNonQueryAsync();
}
cs.InitialCatalog = target;
await using (var conn = new SqlConnection(cs.ConnectionString))
{
    await conn.OpenAsync();
    for (int run = 0; run < 2; run++)
        foreach (var batch in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(batch)) continue;
            await using var cmd = conn.CreateCommand();
            cmd.CommandTimeout = 120;
            cmd.CommandText = batch;
            await cmd.ExecuteNonQueryAsync();
        }
    await using var check = conn.CreateCommand();
    check.CommandText = "SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped=0";
    Check(Convert.ToInt32(await check.ExecuteScalarAsync()) == 65, "SQL script table count");
}
Console.WriteLine("PASS exported SQL applied twice on independent database");
Console.WriteLine("Test databases: " + dbName + ", " + target + " (not deleted)");
