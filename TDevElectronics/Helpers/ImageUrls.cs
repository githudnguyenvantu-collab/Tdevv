using System.Text.RegularExpressions;

namespace TDevElectronics.Helpers
{
    /// <summary>
    /// Quy ước ảnh sản phẩm nhiều kích thước. Mỗi ảnh WebP có ba bản cùng thư mục:
    /// /uploads/abc.webp (chi tiết, tối đa 1600 px), abc-card.webp (thẻ, 800 px), abc-thumb.webp (hình nhỏ, 240 px).
    /// CSDL chỉ lưu đường dẫn bản chi tiết; bản thẻ và bản nhỏ suy ra bằng cách thêm hậu tố. Ảnh cũ (jpg, png) không có bản nhỏ nên dùng nguyên bản.
    /// </summary>
    public static class ImageUrls
    {
        // Kích thước hiển thị (khớp .ph có aspect-ratio 1.3): đặt width/height cho thẻ img để trang không bị nhảy bố cục
        public const int CardW = 800, CardH = 615, ThumbW = 240, ThumbH = 185, DetailW = 1600;

        /// <summary>7 sản phẩm gốc của template đã có ảnh hoặc hình minh họa riêng trong CSS (.ph.&lt;key&gt;): không chèn ảnh thay thế đè lên.</summary>
        public static readonly HashSet<string> TemplateKeys = new(StringComparer.Ordinal)
            { "laptop", "headphones", "hub", "phone", "printer", "chair", "airpods" };

        private static readonly HashSet<string> PlaceholderSlugs = new(StringComparer.Ordinal)
            { "phones", "laptops", "audio", "printers", "office-furniture", "accessories" };

        private static readonly Regex Webp = new(@"^(/(?:uploads|assets/products|assets/placeholders)/[A-Za-z0-9._-]+)\.webp$", RegexOptions.Compiled);

        /// <summary>Đường dẫn bản "card" hoặc "thumb" nếu ảnh là WebP theo quy ước trên; ngược lại giữ nguyên.</summary>
        public static string Variant(string? url, string size)
        {
            if (string.IsNullOrEmpty(url)) return "";
            var m = Webp.Match(url);
            return m.Success ? m.Groups[1].Value + "-" + size + ".webp" : url;
        }

        /// <summary>
        /// Ảnh nhỏ cho thẻ sản phẩm trong chatbot: ảnh thật (bản thumb) nếu có; 7 khóa gốc dùng ảnh trong assets; còn lại dùng ảnh thay thế theo danh mục.
        /// </summary>
        public static string ChatThumb(string key, string? imageUrl, string? categorySlug)
        {
            if (!string.IsNullOrEmpty(imageUrl)) return Thumb(imageUrl);
            if (TemplateKeys.Contains(key))
                return key is "printer" or "chair" ? "/assets/img/" + key + ".svg" : "/assets/products/" + key + "-thumb.webp";
            return Variant(Placeholder(categorySlug), "thumb");
        }

        public static string Card(string? url) => Variant(url, "card");
        public static string Thumb(string? url) => Variant(url, "thumb");

        /// <summary>Ảnh thay thế theo danh mục khi sản phẩm chưa có ảnh (wwwroot/assets/placeholders).</summary>
        public static string Placeholder(string? categorySlug) =>
            "/assets/placeholders/" + (categorySlug != null && PlaceholderSlugs.Contains(categorySlug) ? categorySlug : "accessories") + ".webp";

        /// <summary>
        /// Ảnh dùng cho thẻ sản phẩm: ảnh thật nếu có, ngược lại ảnh thay thế theo danh mục.
        /// Trả null cho 7 khóa gốc của template chưa có ảnh (để CSS minh họa gốc tiếp tục hiển thị).
        /// </summary>
        public static string? ForCard(string key, string? imageUrl, string? categorySlug) =>
            !string.IsNullOrEmpty(imageUrl) ? imageUrl : TemplateKeys.Contains(key) ? null : Placeholder(categorySlug);
    }
}