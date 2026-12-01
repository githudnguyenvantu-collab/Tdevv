using Microsoft.EntityFrameworkCore;
using TDevElectronics.Data;
using TDevElectronics.Models.Entities;

namespace TDevElectronics.Services
{
    public sealed class WishlistService : IWishlistService
    {
        private readonly AppDbContext _db;
        private readonly ILogger<WishlistService> _log;
        public WishlistService(AppDbContext db, ILogger<WishlistService> log) { _db = db; _log = log; }

        public Task<List<string>> GetKeysAsync(int userId) =>
            _db.WishlistItems.AsNoTracking().Where(w => w.UserId == userId && w.Product!.IsActive)
                .OrderBy(w => w.CreatedAt).Select(w => w.Product!.Key).ToListAsync();

        public async Task<List<string>> SetAsync(int userId, string key, bool on)
        {
            key = (key ?? "").Trim();
            if (key.Length is 0 or > 80) return await GetKeysAsync(userId);
            var pid = await _db.Products.Where(p => p.Key == key && p.IsActive).Select(p => (int?)p.Id).FirstOrDefaultAsync();
            if (pid is null) return await GetKeysAsync(userId);
            var row = await _db.WishlistItems.FirstOrDefaultAsync(w => w.UserId == userId && w.ProductId == pid);
            if (on && row is null)
            {
                if (await _db.WishlistItems.CountAsync(w => w.UserId == userId) < WishlistItem.MaxPerUser)
                    _db.WishlistItems.Add(new WishlistItem { UserId = userId, ProductId = pid.Value });
            }
            else if (!on && row is not null) _db.WishlistItems.Remove(row);
            try { await _db.SaveChangesAsync(); }
            catch (DbUpdateException ex) { _log.LogWarning(ex, "Yêu thích: ghi trùng hoặc lỗi, bỏ qua"); _db.ChangeTracker.Clear(); }   // hai lần bấm gần nhau: đã có dòng này rồi
            return await GetKeysAsync(userId);
        }

        public async Task<List<string>> MergeAsync(int userId, IEnumerable<string> keys)
        {
            var wanted = keys.Select(k => (k ?? "").Trim()).Where(k => k.Length is > 0 and <= 80).Distinct().Take(100).ToList();
            if (wanted.Count > 0)
            {
                var have = (await _db.WishlistItems.Where(w => w.UserId == userId).Select(w => w.ProductId).ToListAsync()).ToHashSet();
                var prods = await _db.Products.Where(p => wanted.Contains(p.Key) && p.IsActive).Select(p => p.Id).ToListAsync();
                foreach (var pid in prods)
                {
                    if (have.Count >= WishlistItem.MaxPerUser) break;
                    if (have.Add(pid)) _db.WishlistItems.Add(new WishlistItem { UserId = userId, ProductId = pid });
                }
                try { await _db.SaveChangesAsync(); }
                catch (DbUpdateException ex) { _log.LogWarning(ex, "Yêu thích: gộp danh sách gặp lỗi, bỏ qua"); _db.ChangeTracker.Clear(); }
            }
            return await GetKeysAsync(userId);
        }
    }
}
