using TDevElectronics.Models.ViewModels;

namespace TDevElectronics.Services
{
    /// <summary>Đánh giá sản phẩm lưu CSDL: chỉ người đã nhận hàng được viết, mỗi người một đánh giá cho mỗi sản phẩm, admin duyệt/ẩn.</summary>
    public interface IReviewService
    {
        /// <summary>Dữ liệu đánh giá cho trang chi tiết. Trả null nếu không có sản phẩm. role: "Customer", "Admin" hoặc null (khách vãng lai).</summary>
        Task<ReviewsDto?> GetAsync(string key, int? userId, string? role);
        Task<OpResult> SaveAsync(int userId, string key, int rating, string? comment);
        Task<OpResult> DeleteAsync(int userId, string key);
        /// <summary>Nhập các đánh giá cũ ở localStorage của chính khách (chỉ sản phẩm đã nhận hàng, không ghi đè đánh giá đã có). Trả về số đánh giá đã nhập.</summary>
        Task<int> ImportLegacyAsync(int userId, IReadOnlyList<LegacyReview> items);

        Task<ReviewListViewModel> AdminSearchAsync(string? status, string? keyword, int page, int pageSize);
        Task<OpResult> AdminSetStatusAsync(int reviewId, string status);
        Task<OpResult> AdminDeleteAsync(int reviewId);
    }

    /// <summary>Danh sách yêu thích của khách đăng nhập, lưu CSDL (khóa sản phẩm là cột Slug, cùng khóa với trình duyệt).</summary>
    public interface IWishlistService
    {
        Task<List<string>> GetKeysAsync(int userId);
        Task<List<string>> SetAsync(int userId, string key, bool on);
        /// <summary>Gộp danh sách cũ ở localStorage vào CSDL (một lần khi đăng nhập). Trả về danh sách sau khi gộp.</summary>
        Task<List<string>> MergeAsync(int userId, IEnumerable<string> keys);
    }
}
