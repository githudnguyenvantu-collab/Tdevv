using System.Globalization;
using System.Net;
using System.Text;
using TDevElectronics.Helpers;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Services.Email
{
    /// <summary>
    /// Mẫu email tiếng Việt có dấu cho: xác nhận đặt hàng, đổi trạng thái đơn, hủy đơn, duyệt/từ chối yêu cầu hủy, xác nhận báo giá.
    /// Mọi chữ lấy từ dữ liệu (tên khách, tên sản phẩm, lý do) đều được mã hóa HTML. CSS viết nội tuyến vì ứng dụng email không đọc được CSS ngoài.
    /// </summary>
    public static class EmailTemplates
    {
        private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
        private static string H(string? s) => WebUtility.HtmlEncode(s ?? "");
        private static string Vnd(decimal usd) => Money.ToVnd(usd).ToString("N0", Vi) + " ₫";

        private static string PayName(PaymentMethod m) => m switch
        {
            PaymentMethod.Cod => "Thanh toán khi nhận hàng",
            PaymentMethod.Bank => "Chuyển khoản ngân hàng",
            PaymentMethod.Net30 => "Hóa đơn Net 30",
            PaymentMethod.Qr => "Quét mã QR",
            PaymentMethod.Card => "Thẻ tín dụng/ghi nợ",
            PaymentMethod.Paypal => "PayPal",
            PaymentMethod.Apple => "Apple Pay",
            PaymentMethod.Google => "Google Pay",
            PaymentMethod.Bnpl => "Trả góp 4 kỳ",
            _ => m.ToString()
        };

        private static string PayStatus(string s) => s switch
        {
            "Paid" => "Đã thanh toán",
            "Awaiting transfer" => "Chờ chuyển khoản",
            "Awaiting payment" => "Chờ thanh toán",
            "Invoiced · due in 30 days" => "Đã xuất hóa đơn, hạn thanh toán 30 ngày",
            "1 of 4 paid" => "Đã thanh toán 1/4 kỳ",
            "Pay on delivery" => "Thanh toán khi nhận hàng",
            "Refund pending" => "Chờ hoàn tiền",
            "Refunded" => "Đã hoàn tiền",
            "Cancelled" => "Đã hủy",
            "Failed" => "Thanh toán thất bại",
            _ => s
        };

        // ---------- khung email ----------
        private sealed class Doc
        {
            public readonly StringBuilder Html = new(), Text = new();
            public Doc Para(string text) { Html.Append("<p style=\"margin:0 0 14px;line-height:1.55\">").Append(H(text)).Append("</p>"); Text.AppendLine(text).AppendLine(); return this; }
            public Doc Note(string text, string color)
            {
                Html.Append("<p style=\"margin:0 0 14px;padding:12px 14px;border-radius:10px;background:").Append(color).Append(";line-height:1.55\">").Append(H(text)).Append("</p>");
                Text.AppendLine(text).AppendLine(); return this;
            }
            public Doc Kv(string label, string value)
            {
                Html.Append("<p style=\"margin:0 0 6px\"><span style=\"color:#64748B\">").Append(H(label)).Append(":</span> <b>").Append(H(value)).Append("</b></p>");
                Text.Append(label).Append(": ").AppendLine(value); return this;
            }
            public Doc Raw(string html, string text) { Html.Append(html); Text.Append(text); return this; }
        }

        private static EmailMessage Build(string to, string toName, string subject, string heading, Doc d, string kind, string? baseUrl, string? ctaPath = null, string? ctaText = null)
        {
            var cta = baseUrl != null && ctaPath != null && ctaText != null
                ? $"<p style=\"margin:20px 0\"><a href=\"{H(baseUrl + ctaPath)}\" style=\"display:inline-block;padding:12px 22px;border-radius:10px;background:#3B5BFF;color:#ffffff;text-decoration:none;font-weight:700\">{H(ctaText)}</a></p>" : "";
            var html = "<!DOCTYPE html><html lang=\"vi\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>" + H(subject) + "</title></head>" +
                "<body style=\"margin:0;padding:0;background:#E9EDF3;font-family:Arial,Helvetica,sans-serif;color:#0F172A\">" +
                "<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\"><tr><td align=\"center\" style=\"padding:24px 12px\">" +
                "<table role=\"presentation\" width=\"600\" cellpadding=\"0\" cellspacing=\"0\" style=\"max-width:600px;width:100%;background:#ffffff;border-radius:16px;overflow:hidden\">" +
                "<tr><td style=\"background:#3B5BFF;color:#ffffff;padding:20px 28px;font-size:20px;font-weight:700\">TDev Electronics</td></tr>" +
                "<tr><td style=\"padding:28px\"><h1 style=\"margin:0 0 16px;font-size:22px\">" + H(heading) + "</h1>" + d.Html + cta +
                "<p style=\"margin:24px 0 0;color:#64748B;font-size:13px;line-height:1.5\">Cần hỗ trợ? Hãy trả lời email này hoặc liên hệ đội ngũ TDev trong giờ làm việc, thứ Hai đến thứ Sáu, 9:00 đến 18:00.</p>" +
                "</td></tr></table></td></tr></table></body></html>";
            var text = heading + "\n\n" + d.Text + (baseUrl != null && ctaPath != null ? $"{ctaText}: {baseUrl}{ctaPath}\n\n" : "") +
                "Cần hỗ trợ? Hãy trả lời email này hoặc liên hệ đội ngũ TDev trong giờ làm việc, thứ Hai đến thứ Sáu, 9:00 đến 18:00.\n";
            return new EmailMessage(to, toName, subject, html, text, kind);
        }

        private static void OrderBlock(Doc d, Order o)
        {
            var rows = new StringBuilder();
            var txt = new StringBuilder();
            foreach (var i in o.Items)
            {
                rows.Append("<tr><td style=\"padding:8px 0;border-bottom:1px solid #E2E8F0\">").Append(H(i.ProductName))
                    .Append("</td><td align=\"center\" style=\"padding:8px 6px;border-bottom:1px solid #E2E8F0\">").Append(i.Quantity)
                    .Append("</td><td align=\"right\" style=\"padding:8px 0;border-bottom:1px solid #E2E8F0\">").Append(H(Vnd(i.LineTotal))).Append("</td></tr>");
                txt.Append("- ").Append(i.ProductName).Append(" x").Append(i.Quantity).Append(": ").AppendLine(Vnd(i.LineTotal));
            }
            void Total(string label, string value, bool bold = false)
            {
                var w = bold ? "font-weight:700;font-size:16px;" : "";
                rows.Append("<tr><td colspan=\"2\" align=\"right\" style=\"padding:6px 8px 0 0;").Append(w).Append("color:#475569\">").Append(H(label))
                    .Append("</td><td align=\"right\" style=\"padding:6px 0 0;").Append(w).Append("\">").Append(H(value)).Append("</td></tr>");
                txt.Append(label).Append(": ").AppendLine(value);
            }
            Total("Tạm tính", Vnd(o.Subtotal));
            Total("Vận chuyển", o.Shipping <= 0 ? "Miễn phí" : Vnd(o.Shipping));
            Total("Thuế VAT", Vnd(o.Tax));
            if (o.Fee > 0) Total("Phụ phí thanh toán", Vnd(o.Fee));
            Total("Tổng cộng", Vnd(o.Total), true);
            d.Raw("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"margin:0 0 16px;font-size:14px\"><tr>" +
                  "<th align=\"left\" style=\"padding:0 0 8px;color:#64748B\">Sản phẩm</th><th align=\"center\" style=\"padding:0 6px 8px;color:#64748B\">SL</th><th align=\"right\" style=\"padding:0 0 8px;color:#64748B\">Thành tiền</th></tr>" + rows + "</table>",
                  txt + "\n");
        }

        private static string Hi(string? name) => "Chào " + (string.IsNullOrWhiteSpace(name) ? "bạn" : name.Trim()) + ",";

        // ---------- các mẫu ----------
        public static EmailMessage OrderPlaced(Order o, string? baseUrl)
        {
            var d = new Doc()
                .Para(Hi(o.CustomerName))
                .Para($"Cảm ơn bạn đã đặt hàng tại TDev Electronics. Chúng tôi đã ghi nhận đơn hàng {o.Code}.")
                .Kv("Mã đơn", o.Code)
                .Kv("Phương thức thanh toán", PayName(o.Payment))
                .Kv("Trạng thái thanh toán", PayStatus(o.PaymentStatus))
                .Kv("Giao đến", o.ShippingAddress);
            d.Raw("<div style=\"height:14px\"></div>", "\n");
            OrderBlock(d, o);
            d.Para("Chúng tôi sẽ cập nhật cho bạn khi đơn hàng thay đổi trạng thái.");
            return Build(o.CustomerEmail, o.CustomerName, $"TDev đã nhận đơn hàng {o.Code}", "Cảm ơn bạn đã đặt hàng", d, "order-placed", baseUrl, "/Account", "Xem đơn hàng của tôi");
        }

        public static EmailMessage OrderStatusChanged(Order o, OrderStatus status, string? baseUrl)
        {
            var (subject, line) = status switch
            {
                OrderStatus.Processing => ($"Đơn hàng {o.Code} đang được chuẩn bị", "Chúng tôi đang chuẩn bị và đóng gói hàng cho bạn."),
                OrderStatus.Shipped => ($"Đơn hàng {o.Code} đang được giao", "Đơn hàng đã được bàn giao cho đơn vị vận chuyển và đang trên đường đến bạn."),
                OrderStatus.Delivered => ($"Đơn hàng {o.Code} đã giao thành công", "Đơn hàng đã được giao. Cảm ơn bạn đã mua sắm tại TDev! Bạn có thể đánh giá sản phẩm ngay trên trang sản phẩm."),
                _ => ($"Đơn hàng {o.Code} đã chuyển về chờ xử lý", "Đơn hàng của bạn đang chờ xử lý.")
            };
            var d = new Doc().Para(Hi(o.CustomerName)).Para(line).Kv("Mã đơn", o.Code).Kv("Tổng cộng", Vnd(o.Total));
            return Build(o.CustomerEmail, o.CustomerName, subject, "Cập nhật đơn hàng", d, "order-status", baseUrl, "/Account", "Theo dõi đơn hàng");
        }

        public static EmailMessage OrderCancelled(Order o, string reason, string? baseUrl)
        {
            var d = new Doc().Para(Hi(o.CustomerName)).Para($"Đơn hàng {o.Code} đã được hủy.").Kv("Lý do", reason);
            if (o.NeedsRefund) d.Note("Đơn hàng đã được thanh toán trước nên đang chờ hoàn tiền. Chúng tôi sẽ liên hệ khi hoàn tiền xong.", "#EEF2FF");
            return Build(o.CustomerEmail, o.CustomerName, $"Đơn hàng {o.Code} đã được hủy", "Đơn hàng đã được hủy", d, "order-cancelled", baseUrl, "/Account", "Xem đơn hàng của tôi");
        }

        public static EmailMessage CancelApproved(Order o, string? baseUrl)
        {
            var d = new Doc().Para(Hi(o.CustomerName)).Para($"TDev đã duyệt yêu cầu hủy đơn hàng {o.Code} của bạn.");
            if (o.NeedsRefund) d.Note("Đơn hàng đã được thanh toán trước nên đang chờ hoàn tiền. Chúng tôi sẽ liên hệ khi hoàn tiền xong.", "#EEF2FF");
            return Build(o.CustomerEmail, o.CustomerName, $"TDev đã duyệt yêu cầu hủy đơn {o.Code}", "Yêu cầu hủy đã được duyệt", d, "cancel-approved", baseUrl, "/Account", "Xem đơn hàng của tôi");
        }

        public static EmailMessage CancelRejected(Order o, string reason, string? baseUrl)
        {
            var d = new Doc().Para(Hi(o.CustomerName)).Para($"TDev chưa thể hủy đơn hàng {o.Code} theo yêu cầu của bạn. Đơn hàng vẫn được xử lý bình thường.").Kv("Lý do", reason);
            return Build(o.CustomerEmail, o.CustomerName, $"TDev chưa thể hủy đơn {o.Code}", "Yêu cầu hủy chưa được chấp nhận", d, "cancel-rejected", baseUrl, "/Account", "Xem đơn hàng của tôi");
        }

        public static EmailMessage QuoteReceived(Quote q, string? baseUrl)
        {
            var rows = new StringBuilder(); var txt = new StringBuilder();
            foreach (var i in q.Items)
            {
                rows.Append("<tr><td style=\"padding:8px 0;border-bottom:1px solid #E2E8F0\">").Append(H(i.ProductName))
                    .Append("</td><td align=\"right\" style=\"padding:8px 0;border-bottom:1px solid #E2E8F0\">").Append(i.Quantity).Append("</td></tr>");
                txt.Append("- ").Append(i.ProductName).Append(" x").AppendLine(i.Quantity.ToString(Vi));
            }
            var d = new Doc().Para(Hi(string.IsNullOrWhiteSpace(q.ContactName) ? q.Company : q.ContactName))
                .Para($"TDev đã nhận yêu cầu báo giá {q.Code} của {q.Company}. Chuyên viên phụ trách sẽ kiểm tra tồn kho và phản hồi giá theo số lượng trong vòng một ngày làm việc.")
                .Kv("Mã báo giá", q.Code).Kv("Dự án", q.ProjectName);
            d.Raw("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"margin:10px 0 16px;font-size:14px\"><tr><th align=\"left\" style=\"padding:0 0 8px;color:#64748B\">Sản phẩm</th><th align=\"right\" style=\"padding:0 0 8px;color:#64748B\">Số lượng</th></tr>" + rows + "</table>", "\n" + txt + "\n");
            return Build(q.Email, q.ContactName, $"TDev đã nhận yêu cầu báo giá {q.Code}", "Chúng tôi đã nhận yêu cầu báo giá", d, "quote-received", baseUrl, "/Quotes", "Xem báo giá của tôi");
        }
    }
}
