using DONET_Academy.Backend.BackgroundJobs;
using DONET_Academy.Backend.Services;
using DONET_Academy.Core.Interfaces;
using DONET_Academy.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DONET_Academy.Backend.Extensions;

/// <summary>
/// Điểm đăng ký DI tách biệt theo từng thành viên (TV1–TV5) trong kiến trúc evolve_01.
/// Mỗi thành viên chỉ cần mở rộng hàm AddTvXModule của riêng mình (hoặc tạo file TvXModuleExtensions.cs riêng)
/// để hạn chế tối đa xung đột Git trong Program.cs.
/// </summary>
public static class TeamModuleExtensions
{
    public static IServiceCollection AddTv1Module(this IServiceCollection services)
    {
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<AccountService>();
        services.AddScoped<AccountEmailService>();
        services.TryAddScoped<IPremiumWalletService, PremiumWalletService>();
        services.AddScoped<PremiumService>();
        services.AddScoped<ITeacherEligibilityService, TeacherEligibilityService>();
        services.AddScoped<INotificationService, NotificationService>();
        return services;
    }

    public static IServiceCollection AddTv2Module(this IServiceCollection services)
    {
        // TV2: Tổ hợp môn, Khóa học tri thức + Tiến độ, AI Tutor + Quota ngày
        services.AddScoped<ICombinationService, CombinationService>();
        services.AddScoped<ICourseService, CourseService>();
        services.AddScoped<IAiTutorService, AiTutorService>();
        services.AddSingleton(sp =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            return new Tv2AiTutorOptions
            {
                QuotaFree = config.GetValue("Tv2:AiQuotaFree", 20),
                QuotaPremium = config.GetValue("Tv2:AiQuotaPremium", 100)
            };
        });
        services.AddHttpClient<IAiTextGenerator, Tv2GeminiTextGenerator>(c => c.Timeout = TimeSpan.FromSeconds(30));
        // Mua khóa học cần IWalletService: dùng bản tạm của TV4 cho tới khi TV5 đăng ký WalletService thật.
        services.TryAddScoped<IWalletService, FallbackWalletServiceAdapter>();
        return services;
    }

    public static IServiceCollection AddTv3Module(this IServiceCollection services)
    {
        services.AddScoped<MissionProgressService>();
        services.AddScoped<AttemptCompletion>();
        services.AddScoped<Tv3Transaction>();
        services.AddHostedService<ExpiredDraftWorker>();
        return services;
    }

    public static IServiceCollection AddTv4Module(this IServiceCollection services)
    {
        // TV4 (Minh): Gia sư 1-1, Lịch rảnh, Đặt lịch + Escrow, Phiên học, Hủy 48h, Đánh giá, Cộng đồng & Kiểm duyệt
        services.AddScoped<ITutoringService, TutoringService>();
        services.AddScoped<ICancellationService, CancellationService>();
        services.AddScoped<ICommunityService, CommunityService>();
        // IWalletService is registered by TV5.
        services.AddHostedService<SessionAutoCompletionService>();
        return services;
    }

    public static IServiceCollection AddTv5Module(this IServiceCollection services)
    {
        services.AddScoped<IWalletService, WalletService>();
        services.AddScoped<IRevenueReportService, RevenueReportService>();
        return services;
    }
}
