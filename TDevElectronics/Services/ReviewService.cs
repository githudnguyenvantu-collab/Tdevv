using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using TDevElectronics.Data;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;
using TDevElectronics.Models.ViewModels;

namespace TDevElectronics.Services
{
    public sealed class ReviewService : IReviewService
    {
        private static readonly Regex Ctrl = new(@"[\x00-\x08\x0B\x0C\x0E-\x1F\x7F]", RegexOptions.Compiled);
        private static readonly Regex ManyLines = new(@"\n{3,}", RegexOptions.Compiled);

        private readonly AppDbContext _db;
        private readonly ILogger<ReviewService> _log;
        public ReviewService(AppDbContext db, ILogger<ReviewService> log) { _db = db; _log = log; }

        // ---------- tiện ích ----------
        /// <summary>Làm sạch bình luận: bỏ ký tự điều khiển, chuẩn hóa xuống dòng, cắt khoảng trắng. Không mã hóa HTML (trình duyệt escape khi hiển thị).</summary>
        private static string? Clean(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            s = Ctrl.Replace(s.Replace("\r\n", "\n").Replace('\r', '\n'), "");
            s = ManyLines.Replace(s.Trim(), "\n\n");
            return s.Length == 0 ? null : s;
        }

        /// <summary>"Nguyễn Văn Tú" thành "Tú N." (không lộ họ tên đầy đủ).</summary>
        private static string MaskName(string? full)
        {
            var parts = (full ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "Customer";
            if (parts.Length == 1) return parts[0];
            return parts[^1] + " " + char.ToUpperInvariant(parts[0][0]) + ".";
        }

        /// <summary>Khách được đánh giá khi đã đặt hàng sản phẩm này (không cần đợi giao hàng). Đơn đã hủy thì không tính.</summary>
        private Task<bool> EligibleAsync(int userId, int productId) =>
            _db.OrderItems.AsNoTracking().AnyAsync(oi => oi.ProductId == productId && oi.Order!.UserId == userId && oi.Order.Status != OrderStatus.Cancelled);

        /// <summary>Tính lại Rating và ReviewCount của sản phẩm từ các đánh giá Visible. Dùng SQL trực tiếp để không đụng chốt tồn kho (Stock) của EF.</summary>
        private async Task RecalcAsync(int productId)
        {
            var rows = await _db.ProductReviews.AsNoTracking().Where(r => r.ProductId == productId && r.Status == ReviewStatus.Visible).Select(r => r.Rating).ToListAsync();
            var n = rows.Count;
            var avg = n == 0 ? 0m : Math.Round((decimal)rows.Sum() / n, 1, MidpointRounding.AwayFromZero);
            await _db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.db_Products SET Rating = {avg}, ReviewCount = {n} WHERE ProductId = {productId}");
        }

        // ---------- khách ----------
        public async Task<ReviewsDto?> GetAsync(string key, int? userId, string? role)
        {
            var pid = await _db.Products.AsNoTracking().Where(p => p.Key == key).Select(p => (int?)p.Id).FirstOrDefaultAsync();
            if (pid is null) return null;

            var dist = new int[5];
            var groups = await _db.ProductReviews.AsNoTracking().Where(r => r.ProductId == pid && r.Status == ReviewStatus.Visible)
                .GroupBy(r => r.Rating).Select(g => new { Star = g.Key, N = g.Count() }).ToListAsync();
            foreach (var g in groups) if (g.Star is >= 1 and <= 5) dist[g.Star - 1] = g.N;
            var count = dist.Sum();
            var avg = count == 0 ? 0m : Math.Round((decimal)Enumerable.Range(0, 5).Sum(i => dist[i] * (i + 1)) / count, 1, MidpointRounding.AwayFromZero);

            var rows = await _db.ProductReviews.AsNoTracking().Include(r => r.User)
                .Where(r => r.ProductId == pid && (r.Status == ReviewStatus.Visible || r.UserId == userId))
                .OrderByDescending(r => r.CreatedAt).Take(50).ToListAsync();
            var items = rows.Select(r => new ReviewItemDto(r.Id, MaskName(r.User?.FullName), r.Rating, r.Comment ?? "",
                r.CreatedAt.ToString("yyyy-MM-dd"), userId != null && r.UserId == userId, r.Status == ReviewStatus.Hidden)).ToList();

            ProductReview? mine = null;
            if (userId != null) mine = await _db.ProductReviews.AsNoTracking().FirstOrDefaultAsync(r => r.ProductId == pid && r.UserId == userId);

            bool can = false; string? reason = null;
            if (userId is null) reason = "signin";
            else if (!string.Equals(role, UserRoles.Customer, StringComparison.OrdinalIgnoreCase)) reason = "admin";
            else if (!await EligibleAsync(userId.Value, pid.Value)) reason = "not_purchased";
            else can = true;

            return new ReviewsDto(key, avg, count, dist, items, can, reason, mine?.Rating, mine?.Comment);
        }

        public async Task<OpResult> SaveAsync(int userId, string key, int rating, string? comment)
        {
            if (rating is < 1 or > 5) return new OpResult(false, "Please choose a star rating from 1 to 5.");
            var text = Clean(comment);
            if (text != null && text.Length > ProductReview.MaxComment) return new OpResult(false, "Your comment is too long (up to 1,000 characters).");
            var pid = await _db.Products.Where(p => p.Key == key && p.IsActive).Select(p => (int?)p.Id).FirstOrDefaultAsync();
            if (pid is null) return new OpResult(false, "Product not found.");
            if (!await EligibleAsync(userId, pid.Value)) return new OpResult(false, "Only customers who have ordered this product can write a review.");

            var r = await _db.ProductReviews.FirstOrDefaultAsync(x => x.UserId == userId && x.ProductId == pid);
            if (r is null) _db.ProductReviews.Add(new ProductReview { UserId = userId, ProductId = pid.Value, Rating = rating, Comment = text });
            else { r.Rating = rating; r.Comment = text; r.UpdatedAt = DateTime.UtcNow; }      // sửa đánh giá: giữ nguyên trạng thái duyệt
            try { await _db.SaveChangesAsync(); }
            catch (DbUpdateException ex) { _log.LogWarning(ex, "Không lưu được đánh giá (user {User}, product {Product})", userId, pid); return new OpResult(false, "Could not save your review. Please try again."); }
            await RecalcAsync(pid.Value);
            return new OpResult(true, "Thanks for your review!");
        }

        public async Task<OpResult> DeleteAsync(int userId, string key)
        {
            var pid = await _db.Products.Where(p => p.Key == key).Select(p => (int?)p.Id).FirstOrDefaultAsync();
            if (pid is null) return new OpResult(false, "Product not found.");
            var r = await _db.ProductReviews.FirstOrDefaultAsync(x => x.UserId == userId && x.ProductId == pid);
            if (r is null) return new OpResult(false, "You have not reviewed this product.");
            _db.ProductReviews.Remove(r);
            await _db.SaveChangesAsync();
            await RecalcAsync(pid.Value);
            return new OpResult(true, "Your review was deleted.");
        }

        public async Task<int> ImportLegacyAsync(int userId, IReadOnlyList<LegacyReview> items)
        {
            var imported = 0; var touched = new HashSet<int>();
            foreach (var it in items.Take(50))
            {
                if (string.IsNullOrWhiteSpace(it.Key) || it.Rating is < 1 or > 5) continue;
                var pid = await _db.Products.Where(p => p.Key == it.Key && p.IsActive).Select(p => (int?)p.Id).FirstOrDefaultAsync();
                if (pid is null) continue;
                if (await _db.ProductReviews.AnyAsync(x => x.UserId == userId && x.ProductId == pid)) continue;   // không ghi đè
                if (!await EligibleAsync(userId, pid.Value)) continue;                                           // phải đã đặt hàng
                var text = Clean(it.Comment); if (text != null && text.Length > ProductReview.MaxComment) text = text[..ProductReview.MaxComment];
                _db.ProductReviews.Add(new ProductReview { UserId = userId, ProductId = pid.Value, Rating = it.Rating, Comment = text });
                try { await _db.SaveChangesAsync(); imported++; touched.Add(pid.Value); }
                catch (DbUpdateException ex) { _log.LogWarning(ex, "Bỏ qua đánh giá cũ không nhập được"); _db.ChangeTracker.Clear(); }
            }
            foreach (var pid in touched) await RecalcAsync(pid);
            return imported;
        }

        // ---------- admin ----------
        public async Task<ReviewListViewModel> AdminSearchAsync(string? status, string? keyword, int page, int pageSize)
        {
            var all = _db.ProductReviews.AsNoTracking();
            var q = all;
            if (ReviewStatus.IsValid(status)) q = q.Where(r => r.Status == status);
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim().ToLower();
                q = q.Where(r => r.Product!.Name.ToLower().Contains(kw) || r.Product.Sku.ToLower().Contains(kw)
                              || r.User!.FullName.ToLower().Contains(kw) || r.User.Email.ToLower().Contains(kw) || (r.Comment ?? "").ToLower().Contains(kw));
            }
            var total = await q.CountAsync();
            page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)));
            var rows = await q.OrderByDescending(r => r.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize)
                .Select(r => new ReviewAdminRow(r.Id, r.Product!.Name, r.Product.Sku, r.User!.FullName, r.User.Email, r.Rating, r.Comment ?? "", r.Status, r.CreatedAt)).ToListAsync();
            return new ReviewListViewModel
            {
                Reviews = new PagedList<ReviewAdminRow> { Items = rows, Page = page, PageSize = pageSize, Total = total },
                Status = status, Keyword = keyword,
                VisibleCount = await all.CountAsync(r => r.Status == ReviewStatus.Visible),
                HiddenCount = await all.CountAsync(r => r.Status == ReviewStatus.Hidden)
            };
        }

        public async Task<OpResult> AdminSetStatusAsync(int reviewId, string status)
        {
            if (!ReviewStatus.IsValid(status)) return new OpResult(false, "Invalid status.");
            var r = await _db.ProductReviews.FirstOrDefaultAsync(x => x.Id == reviewId);
            if (r is null) return new OpResult(false, "Review not found.");
            r.Status = status; r.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            await RecalcAsync(r.ProductId);
            return new OpResult(true, status == ReviewStatus.Hidden ? "Review hidden from the storefront." : "Review is visible again.");
        }

        public async Task<OpResult> AdminDeleteAsync(int reviewId)
        {
            var r = await _db.ProductReviews.FirstOrDefaultAsync(x => x.Id == reviewId);
            if (r is null) return new OpResult(false, "Review not found.");
            var pid = r.ProductId;
            _db.ProductReviews.Remove(r);
            await _db.SaveChangesAsync();
            await RecalcAsync(pid);
            return new OpResult(true, "Review deleted.");
        }
    }
}
