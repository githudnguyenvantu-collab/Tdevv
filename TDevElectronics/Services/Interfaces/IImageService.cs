namespace TDevElectronics.Services
{
    public enum ImageKind { Main, Gallery, Banner, Avatar }

    /// <summary>
    /// Tải và xử lý ảnh: chỉ jpg, png, webp (kiểm tra theo nội dung thật), tối đa 5 MB. Ảnh sản phẩm (chính và phụ) luôn lưu WebP với 3 kích thước
    /// (chi tiết 900 px, thẻ 480 px, hình nhỏ 160 px, xem Helpers/ImageUrls); banner ≤1600px. Lưu wwwroot/uploads với tên ngẫu nhiên.
    /// </summary>
    public interface IImageService
    {
        public const long MaxBytes = 5 * 1024 * 1024;
        /// <summary>Lưu ảnh, trả về đường dẫn dạng /uploads/xxxx.jpg. Ném ArgumentException (thông báo tiếng Việt) nếu ảnh không hợp lệ.</summary>
        Task<string> SaveAsync(IFormFile file, ImageKind kind);
        /// <summary>Xóa file ảnh trong uploads (bỏ qua nếu không phải ảnh do admin tải lên).</summary>
        void Delete(string? url);
    }
}
