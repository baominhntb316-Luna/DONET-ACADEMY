# P3 — SQL Server database review
Branch: feature/sqlserver-database-p3, based on integration-review-20261205.
65 application entities (55 UML, 2 TV3 tracking, 7 ASP.NET Identity, 1 course favorites); 66 physical tables with EF migration history. Existing P3 databases upgrade via an additional migration; no reset.

## Development setup
1. Pull this branch; use .NET 10 SDK and SQL Server LocalDB.
2. Check that Migrations/ApplicationDbContextModelSnapshot.cs and scripts/DONET_Academy_FullSchema_SqlServer.sql are present. If not, run `pwsh -File scripts/New-P3Migration.ps1` (requires internet for NuGet and EF tool). This generates files; does not alter existing database.
3. Stop old hosts. From repository root:
```powershell
sqllocaldb start MSSQLLocalDB
$env:DatabaseProvider__Mode = "SqlServer"
$env:ConnectionStrings__DefaultConnection = 'Server=(localdb)\MSSQLLocalDB;Database=DONET_Academy_V2_DB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true'
$env:Tv1__CreateSchema = "true"
$env:Tv1__SeedDemo = "true"
$env:Tv1__AdminEmail = "admin@donet.academy"
$env:Tv1__AdminPassword = Read-Host 'Admin demo password'
$env:Tv1__DemoPassword = Read-Host 'Student/teacher demo password'
dotnet run --project DONET_Academy.Backend --launch-profile Backend
```
Frontend: `dotnet run --project DONET_Academy.Web --launch-profile http`.
Check /api/health shows SqlServer. In SSMS connect (localdb)\MSSQLLocalDB and select new DB. Do not drop old DONET_Academy_DB. Migration from legacy data is not implemented; export/back up and map existing data separately. On Production apply reviewed migration SQL in advance; disable CreateSchema and SeedDemo. No external payment or video provider enabled.

## Validation
CI windows job generates or verifies migration, checks entire model, runs migration and distributable script on two new isolated LocalDB databases twice, tests demo/reference seeds and stale wallet writes, then TV3 SQL API tests. Generated integration migration and SQL files are committed to the candidate branch after checks pass. InMemory CI still covers TV1/TV3/TV5 and integration review. Check actual workflow results; do not infer success from script existence.
Demo wallets are sample data only. Payment and withdrawal endpoints remain disabled on SQL Server until real provider integration. RowVersion plus existing transaction/unique-index logic protect writes, but concurrency of every business operation, real provider and SMTP/SignalR still need separate tests. Daily default tasks are seeded for Vietnam day at startup; automatically generating future days while server stays up is not yet implemented.
