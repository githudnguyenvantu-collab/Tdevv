using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TDevElectronics.Models.Entities;

namespace TDevElectronics.Data.Configurations
{
    public class ProductReviewConfiguration : IEntityTypeConfiguration<ProductReview>
    {
        public void Configure(EntityTypeBuilder<ProductReview> b)
        {
            b.ToTable("db_ProductReviews");
            b.Property(x => x.Id).HasColumnName("ReviewId");
            b.Property(x => x.Rating).HasConversion<byte>();               // TINYINT, 1..5
            b.Property(x => x.Status).HasMaxLength(10);
            b.Property(x => x.Comment).HasMaxLength(ProductReview.MaxComment);
            b.HasIndex(x => new { x.UserId, x.ProductId }).IsUnique();
            b.HasIndex(x => new { x.ProductId, x.Status });
            b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class WishlistItemConfiguration : IEntityTypeConfiguration<WishlistItem>
    {
        public void Configure(EntityTypeBuilder<WishlistItem> b)
        {
            b.ToTable("db_WishlistItems");
            b.Property(x => x.Id).HasColumnName("WishlistId");
            b.HasIndex(x => new { x.UserId, x.ProductId }).IsUnique();
            b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
