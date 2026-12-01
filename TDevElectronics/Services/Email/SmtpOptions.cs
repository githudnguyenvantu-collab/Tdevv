namespace TDevElectronics.Services.Email
{
    /// <summary>
    /// Cấu hình gửi email (appsettings.json mục "Smtp"). Chỉ để trống ở file cấu hình: Host, tài khoản và mật khẩu đặt bằng
    /// User Secrets hoặc biến môi trường (Smtp__Host, Smtp__UserName, Smtp__Password...). Chưa có Host và FromAddress thì hệ thống KHÔNG gửi email,
    /// chỉ ghi log, và giao diện không được nói là đã gửi.
    /// </summary>
    public sealed class SmtpOptions
    {
        public string Host { get; set; } = "";
        public int Port { get; set; } = 587;
        /// <summary>StartTls (cổng 587, mặc định), SslOnConnect (cổng 465) hoặc None (chỉ dùng cho máy chủ thử nghiệm nội bộ).</summary>
        public string Security { get; set; } = "StartTls";
        public string UserName { get; set; } = "";
        public string Password { get; set; } = "";
        public string FromAddress { get; set; } = "";
        public string FromName { get; set; } = "TDev Electronics";
        /// <summary>Địa chỉ website công khai (ví dụ https://tdev.example.com) để gắn nút "Xem đơn hàng" trong email. Để trống thì bỏ nút.</summary>
        public string PublicBaseUrl { get; set; } = "";

        public bool IsConfigured => !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(FromAddress);
    }
}
