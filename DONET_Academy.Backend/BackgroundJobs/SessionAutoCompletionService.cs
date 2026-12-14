using DONET_Academy.Core.Interfaces;

namespace DONET_Academy.Backend.BackgroundJobs;

/// <summary>
/// BackgroundService tự động xử lý các phiên học 1-1 mỗi 15 giây (mất Wi-Fi / mất heartbeat 75s -> đóng web quá 1 phút, vắng mặt 15 phút đầu giờ, rời phòng 10 phút đơn phương hoặc cả hai rời phòng, và quá hạn 2 giờ).
/// </summary>
public sealed class SessionAutoCompletionService(
    IServiceScopeFactory scopeFactory,
    ILogger<SessionAutoCompletionService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Đợi 10 giây sau khi khởi động rồi quét định kỳ mỗi 15 giây
        try { await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var tutoring = scope.ServiceProvider.GetRequiredService<ITutoringService>();
                var completed = await tutoring.AutoCompleteOverdueSessionsAsync(stoppingToken);
                if (completed > 0)
                    logger.LogInformation("Đã tự động xử lý {Count} phiên học 1-1.", completed);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Lỗi trong tiến trình tự động xử lý phiên học 1-1.");
            }

            try { await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
