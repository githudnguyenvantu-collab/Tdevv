using System.ComponentModel.DataAnnotations;
using System.Threading.Channels;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace TDevElectronics.Services.Email
{
    public sealed record EmailMessage(string To, string ToName, string Subject, string Html, string Text, string Kind);

    /// <summary>Hàng đợi email: đặt hàng không phải chờ SMTP. Chưa cấu hình SMTP thì Enqueue trả false (chỉ ghi log).</summary>
    public interface IEmailService
    {
        bool IsConfigured { get; }
        /// <summary>Địa chỉ website công khai (đã bỏ dấu / cuối) hoặc null.</summary>
        string? PublicBaseUrl { get; }
        /// <summary>Xếp email vào hàng đợi. Trả true CHỈ KHI SMTP đã cấu hình và email được nhận vào hàng đợi (chưa có nghĩa đã tới hộp thư).</summary>
        bool Enqueue(EmailMessage message);
    }

    public sealed class EmailService : IEmailService
    {
        private readonly Channel<EmailMessage> _queue = Channel.CreateBounded<EmailMessage>(new BoundedChannelOptions(500) { SingleReader = true });
        private readonly IOptionsMonitor<SmtpOptions> _opt;
        private readonly ILogger<EmailService> _log;

        public EmailService(IOptionsMonitor<SmtpOptions> opt, ILogger<EmailService> log) { _opt = opt; _log = log; }

        internal ChannelReader<EmailMessage> Reader => _queue.Reader;
        public bool IsConfigured => _opt.CurrentValue.IsConfigured;
        public string? PublicBaseUrl => string.IsNullOrWhiteSpace(_opt.CurrentValue.PublicBaseUrl) ? null : _opt.CurrentValue.PublicBaseUrl.Trim().TrimEnd('/');

        public bool Enqueue(EmailMessage m)
        {
            if (!IsConfigured)
            {
                _log.LogInformation("SMTP chưa cấu hình: bỏ qua email '{Kind}' gửi tới {To}.", m.Kind, Mask(m.To));
                return false;
            }
            if (string.IsNullOrWhiteSpace(m.To) || m.To.Contains('\r') || m.To.Contains('\n') || !new EmailAddressAttribute().IsValid(m.To))
            {
                _log.LogWarning("Địa chỉ email không hợp lệ, bỏ qua email '{Kind}': {To}", m.Kind, Mask(m.To));
                return false;
            }
            if (!_queue.Writer.TryWrite(m))
            {
                _log.LogWarning("Hàng đợi email đầy, bỏ qua email '{Kind}' gửi tới {To}.", m.Kind, Mask(m.To));
                return false;
            }
            return true;
        }

        /// <summary>a***@example.com: không ghi địa chỉ đầy đủ vào log.</summary>
        internal static string Mask(string? email)
        {
            if (string.IsNullOrEmpty(email)) return "(trống)";
            var at = email.IndexOf('@');
            return at <= 0 ? "***" : email[0] + "***" + email[at..];
        }
    }

    /// <summary>Lấy email từ hàng đợi và gửi bằng MailKit. Thử tối đa 3 lần (chờ 5 rồi 20 giây); thất bại hẳn thì ghi lỗi vào log.</summary>
    public sealed class EmailSenderService : BackgroundService
    {
        private static readonly TimeSpan[] Delays = { TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(20) };
        private readonly EmailService _svc;
        private readonly IOptionsMonitor<SmtpOptions> _opt;
        private readonly ILogger<EmailSenderService> _log;

        public EmailSenderService(EmailService svc, IOptionsMonitor<SmtpOptions> opt, ILogger<EmailSenderService> log) { _svc = svc; _opt = opt; _log = log; }

        protected override async Task ExecuteAsync(CancellationToken stop)
        {
            try
            {
                await foreach (var m in _svc.Reader.ReadAllAsync(stop))
                {
                    for (var attempt = 0; ; attempt++)
                    {
                        try { await SendAsync(m, stop); _log.LogInformation("Đã gửi email '{Kind}' tới {To}.", m.Kind, EmailService.Mask(m.To)); break; }
                        catch (OperationCanceledException) when (stop.IsCancellationRequested) { return; }
                        catch (Exception ex)
                        {
                            if (attempt >= Delays.Length)
                            {
                                _log.LogError(ex, "Gửi email '{Kind}' tới {To} thất bại sau {N} lần thử.", m.Kind, EmailService.Mask(m.To), attempt + 1);
                                break;
                            }
                            _log.LogWarning(ex, "Gửi email '{Kind}' tới {To} lỗi (lần {N}), sẽ thử lại.", m.Kind, EmailService.Mask(m.To), attempt + 1);
                            await Task.Delay(Delays[attempt], stop);
                        }
                    }
                }
            }
            catch (OperationCanceledException) { /* ứng dụng đang tắt */ }
        }

        private async Task SendAsync(EmailMessage m, CancellationToken ct)
        {
            var o = _opt.CurrentValue;
            if (!o.IsConfigured) throw new InvalidOperationException("SMTP chưa cấu hình.");
            var msg = new MimeMessage();
            msg.From.Add(new MailboxAddress(o.FromName, o.FromAddress));
            msg.To.Add(new MailboxAddress(m.ToName, m.To));
            msg.Subject = m.Subject;
            msg.Body = new BodyBuilder { HtmlBody = m.Html, TextBody = m.Text }.ToMessageBody();

            var sec = o.Security switch { "SslOnConnect" => SecureSocketOptions.SslOnConnect, "None" => SecureSocketOptions.None, _ => SecureSocketOptions.StartTls };
            using var client = new SmtpClient();
            client.Timeout = 20_000;
            await client.ConnectAsync(o.Host, o.Port, sec, ct);
            if (!string.IsNullOrEmpty(o.UserName)) await client.AuthenticateAsync(o.UserName, o.Password, ct);
            await client.SendAsync(msg, ct);
            await client.DisconnectAsync(true, ct);
        }
    }
}
