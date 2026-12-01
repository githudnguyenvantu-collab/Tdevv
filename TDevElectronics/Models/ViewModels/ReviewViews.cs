namespace TDevElectronics.Models.ViewModels
{
    /// <summary>Một đánh giá gửi về trình duyệt. Name đã rút gọn (ví dụ "Tú N."), Mine/Hidden chỉ có ý nghĩa với người đang xem.</summary>
    public sealed record ReviewItemDto(int Id, string Name, int Rating, string Comment, string Date, bool Mine, bool Hidden);

    /// <summary>Dữ liệu đánh giá của một sản phẩm: điểm trung bình, số đánh giá, phân bố 1 đến 5 sao (do server tính) và quyền viết của người xem.</summary>
    public sealed record ReviewsDto(string Key, decimal Avg, int Count, int[] Dist, IReadOnlyList<ReviewItemDto> Items,
                                    bool CanReview, string? Reason, int? MyRating, string? MyComment);

    /// <summary>Đánh giá cũ trong localStorage ('tdev-rv') cần nhập lên CSDL một lần khi khách đăng nhập.</summary>
    public sealed record LegacyReview(string? Key, int Rating, string? Comment);

    /// <summary>Một dòng trong bảng duyệt đánh giá của admin.</summary>
    public sealed record ReviewAdminRow(int Id, string ProductName, string ProductSku, string UserName, string Email,
                                        int Rating, string Comment, string Status, DateTime CreatedAt);

    public sealed class ReviewListViewModel
    {
        public PagedList<ReviewAdminRow> Reviews { get; init; } = new();
        public string? Status { get; init; }
        public string? Keyword { get; init; }
        public int VisibleCount { get; init; }
        public int HiddenCount { get; init; }
    }
}
