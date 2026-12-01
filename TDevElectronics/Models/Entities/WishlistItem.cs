namespace TDevElectronics.Models.Entities
{
    /// <summary>Một sản phẩm yêu thích của khách (dbo.db_WishlistItems). UNIQUE (UserId, ProductId): không lưu trùng.</summary>
    public class WishlistItem
    {
        public const int MaxPerUser = 200;

        public int Id { get; set; }
        public int UserId { get; set; }
        public User? User { get; set; }
        public int ProductId { get; set; }
        public Product? Product { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
