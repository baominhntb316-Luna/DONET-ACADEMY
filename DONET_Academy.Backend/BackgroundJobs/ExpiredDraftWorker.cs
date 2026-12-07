using System.Text.Json;
using DONET_Academy.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

using DONET_Academy.Core.Contracts.Tv3;
using DONET_Academy.Infrastructure.Services;
using DONET_Academy.Backend.Services;

namespace DONET_Academy.Backend.BackgroundJobs;

public sealed class ExpiredDraftWorker(IServiceScopeFactory scopes, ILogger<ExpiredDraftWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await timer.WaitForNextTickAsync(ct))
        {
            try { await FinishExpiredAsync(ct); }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogError(ex, "Could not process expired TV3 drafts");
            }
        }
    }

    private async Task FinishExpiredAsync(CancellationToken ct)
    {
        using var scan = scopes.CreateScope();
        var attempts = scan.ServiceProvider.GetRequiredService<ApplicationDbContext>().BaiLams;
        var pending = await attempts.Where(x => !x.DaNop && x.DraftAnswers != null && x.ExpiresUtc < DateTime.UtcNow)
            .OrderBy(x => x.ExpiresUtc).ThenBy(x => x.MaBaiLam).Take(100)
            .Select(x => new { Id=x.MaBaiLam, Student=x.MaHoSoHocSinh }).ToListAsync(ct);
        foreach (var candidate in pending)
        {
            using var scope = scopes.CreateScope();
            var services = scope.ServiceProvider;
            await services.GetRequiredService<ExaminationTransaction>().RunAsync(candidate.Student, async () =>
            {
                var row = await services.GetRequiredService<ApplicationDbContext>().BaiLams.FindAsync([candidate.Id], ct);
                if (row == null || row.DaNop || row.DraftAnswers == null) return false;
                var answers = JsonSerializer.Deserialize<Selection[]>(row.DraftAnswers)!;
                return await services.GetRequiredService<AttemptCompletion>().FinishAsync(row, answers, row.ExpiresUtc!.Value);
            }, ct);
        }
    }
}
