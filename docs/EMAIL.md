# Email thật (MailKit)

## Hành vi
- Có 5 mẫu email tiếng Việt: xác nhận đặt hàng (kèm danh sách hàng, tổng tiền), đổi trạng thái đơn, hủy đơn, duyệt hoặc từ chối yêu cầu hủy, xác nhận báo giá.
- Email được xếp vào hàng đợi và gửi nền (thử tối đa 3 lần), nên đặt hàng không phải chờ máy chủ email.
- **Chưa cấu hình SMTP** (thiếu `Smtp:Host` hoặc `Smtp:FromAddress`): hệ thống chỉ ghi log "SMTP chưa cấu hình..." và giao diện KHÔNG nói là đã gửi (màn hình đặt hàng thành công chỉ hiện dòng về email khi SMTP đã bật).
- Log không ghi địa chỉ email đầy đủ (dạng `a***@example.com`).

## Cấu hình (không ghi vào appsettings.json)
Chạy trong thư mục `TDevElectronics` (ví dụ dùng Gmail với "Mật khẩu ứng dụng", hoặc Mailtrap/Brevo/SendGrid):

    dotnet user-secrets set "Smtp:Host" "smtp.gmail.com"
    dotnet user-secrets set "Smtp:Port" "587"
    dotnet user-secrets set "Smtp:Security" "StartTls"
    dotnet user-secrets set "Smtp:UserName" "ten@gmail.com"
    dotnet user-secrets set "Smtp:Password" "MAT_KHAU_UNG_DUNG"
    dotnet user-secrets set "Smtp:FromAddress" "ten@gmail.com"
    dotnet user-secrets set "Smtp:FromName" "TDev Electronics"
    dotnet user-secrets set "Smtp:PublicBaseUrl" "https://localhost:7266"

Môi trường thật dùng biến môi trường `Smtp__Host`, `Smtp__Password`... (hai dấu gạch dưới). `Security`: `StartTls` (cổng 587), `SslOnConnect` (cổng 465) hoặc `None`.
`PublicBaseUrl` dùng để gắn nút "Xem đơn hàng" trong email (để trống thì bỏ nút).

## Kiểm tra
1. Cấu hình SMTP như trên, chạy lại ứng dụng.
2. Đặt một đơn với email của bạn: hộp thư nhận "TDev đã nhận đơn hàng TD-xxxx".
3. Admin đổi trạng thái đơn (Processing, Shipped, Delivered), hủy đơn hoặc duyệt/từ chối yêu cầu hủy: khách nhận email tương ứng.
4. Gửi một yêu cầu báo giá: nhận "TDev đã nhận yêu cầu báo giá Q-xxxx".
5. Tắt SMTP (xóa `Smtp:Host`): đặt đơn vẫn thành công, log ghi "SMTP chưa cấu hình", màn hình thành công không có dòng email.
