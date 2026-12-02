using System.Net;
using System.Net.Mail;
using DONET_Academy.Core.Entities;
using Microsoft.AspNetCore.Identity;

namespace DONET_Academy.Backend.Services;

public sealed class AccountEmailService(IConfiguration config, UserManager<ApplicationUser> users, ILogger<AccountEmailService> log)
{
    public bool Enabled => !string.IsNullOrWhiteSpace(config["Tv1:Smtp:Host"]) &&
        !string.IsNullOrWhiteSpace(config["Tv1:Smtp:From"]) && Uri.TryCreate(config["Tv1:FrontendBaseUrl"],UriKind.Absolute,out _);
    public async Task SendConfirmationAsync(ApplicationUser user)
    {
        if (!Enabled || user.EmailConfirmed || user.Email==null) return;
        var token=await users.GenerateEmailConfirmationTokenAsync(user);
        await SendAsync(user.Email,"Xác minh email DONET",Link("ConfirmEmail",user.Email,token));
    }
    public async Task SendResetAsync(ApplicationUser user)
    {
        if (!Enabled || user.Email==null || !user.EmailConfirmed) return;
        var token=await users.GeneratePasswordResetTokenAsync(user);
        await SendAsync(user.Email,"Đặt lại mật khẩu DONET",Link("ResetPassword",user.Email,token));
    }
    private string Link(string action,string email,string token) =>
        config["Tv1:FrontendBaseUrl"]!.TrimEnd('/') + "/Account/" + action + "?email=" + Uri.EscapeDataString(email) + "&token=" + Uri.EscapeDataString(token);
    private async Task SendAsync(string to,string subject,string url)
    {
        try
        {
            using var mail=new MailMessage(config["Tv1:Smtp:From"]!,to,subject,"Mở liên kết sau để thực hiện yêu cầu của bạn. Nếu bạn không yêu cầu, hãy bỏ qua thư này.\n"+url);
            using var smtp=new SmtpClient(config["Tv1:Smtp:Host"]!,config.GetValue("Tv1:Smtp:Port",587)){EnableSsl=true,Timeout=15000};
            if (!string.IsNullOrWhiteSpace(config["Tv1:Smtp:User"])) smtp.Credentials=new NetworkCredential(config["Tv1:Smtp:User"],config["Tv1:Smtp:Password"]);
            await smtp.SendMailAsync(mail);
        }
        catch(Exception ex) when(ex is SmtpException or FormatException or InvalidOperationException)
        { log.LogWarning("Mail delivery failed ({Type}); user can request another message.",ex.GetType().Name); }
    }
}
