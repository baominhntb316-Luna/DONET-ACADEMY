using DONET_Academy.Core.Interfaces;

namespace DONET_Academy.Backend.BackgroundJobs;

/// <summary>
/// BackgroundService tự động nghiệm thu các phiên học 1-1 đã kết thúc quá 2 giờ và không có khiếu nại/yêu cầu hủy.
/// </summary>
public sealed class SessionAutoCompletionService(
    IServiceScopeFactory scopeFactory,
    ILogger<SessionAutoCompletionService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Đợi 30 giây sau khi khởi động rồi quét định kỳ mỗi 1 phút
        try { await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var tutoring = scope.ServiceProvider.GetRequiredService<ITutoringService>();
                var completed = await tutoring.AutoCompleteOverdueSessionsAsync(stoppingToken);
                if (completed > 0)
                    logger.LogInformation("Đã tự động nghiệm thu và quyết toán {Count} phiên học 1-1 quá hạn.", completed);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Lỗi trong tiến trình tự động nghiệm thu phiên học 1-1.");
            }

            try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
