using DONET_Academy.Backend.Services;
using DONET_Academy.Core.Interfaces;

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
        services.AddScoped<ITeacherEligibilityService, TeacherEligibilityService>();
        services.AddScoped<INotificationService, NotificationService>();
        return services;
    }

    public static IServiceCollection AddTv2Module(this IServiceCollection services)
    {
        // TV2: Đăng ký LearningService, CombinationService, AiTutorService tại đây.
        return services;
    }

    public static IServiceCollection AddTv3Module(this IServiceCollection services)
    {
        // TV3: Đăng ký ExamService, GradingService, AssignmentService, GamificationService tại đây.
        return services;
    }

    public static IServiceCollection AddTv4Module(this IServiceCollection services)
    {
        // TV4 (Minh): Đăng ký TutoringService, CancellationService, CommunityService tại đây.
        return services;
    }

    public static IServiceCollection AddTv5Module(this IServiceCollection services)
    {
        // TV5: Đăng ký IWalletService, IPremiumWalletService, IRevenueReportService tại đây.
        return services;
    }
}
