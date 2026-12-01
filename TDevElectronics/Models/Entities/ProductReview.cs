using System.ComponentModel.DataAnnotations;

namespace TDevElectronics.Models.Entities
{
    /// <summary>Trạng thái đánh giá: hiện cho mọi người hoặc bị admin ẩn (vẫn lưu, chủ đánh giá vẫn thấy và được xóa).</summary>
    public static class ReviewStatus
    {
        public const string Visible = "visible", Hidden = "hidden";
        public static bool IsValid(string? s) => s is Visible or Hidden;
    }

    /// <summary>
    /// Đánh giá sản phẩm (dbo.db_ProductReviews). Mỗi khách chỉ có một đánh giá cho mỗi sản phẩm (UNIQUE UserId + ProductId)
    /// và chỉ viết được khi đã có đơn Delivered chứa sản phẩm đó. Điểm trung bình và số đánh giá do server tính từ các dòng Visible.
    /// </summary>
    public class ProductReview
    {
        public const int MaxComment = 1000;

        public int Id { get; set; }
        public int UserId { get; set; }
        public User? User { get; set; }
        public int ProductId { get; set; }
        public Product? Product { get; set; }
        /// <summary>1 đến 5 sao (cột TINYINT có CHECK).</summary>
        public int Rating { get; set; }
        [MaxLength(MaxComment)] public string? Comment { get; set; }
        [Required, MaxLength(10)] public string Status { get; set; } = ReviewStatus.Visible;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }
}
