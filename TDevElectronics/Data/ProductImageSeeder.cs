using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace TDevElectronics.Data
{
    /// <summary>
    /// Nạp ảnh sản phẩm từ seed (Data/Seed/catalog.json, trường "Image") và từ thư mục wwwroot/assets/products. Chạy mỗi lần khởi động, chạy lại vẫn an toàn.
    /// Cách thêm ảnh thật: đặt file gốc tên theo KHÓA sản phẩm (ví dụ galaxy-s25-ultra.jpg) vào wwwroot/assets/products rồi khởi động lại app.
    /// App tự tạo ba bản WebP (chi tiết 900 px, thẻ 480 px, hình nhỏ 160 px) và gán ảnh chính cho sản phẩm CHƯA có ảnh
    /// (ảnh admin đã tải lên không bao giờ bị ghi đè). Sản phẩm chưa có file nào thì thẻ hiển thị ảnh thay thế theo danh mục.
    /// </summary>
    public static class ProductImageSeeder
    {
        private static readonly Regex SafeKey = new(@"^[a-z0-9-]{1,60}$", RegexOptions.Compiled);
        private static readonly string[] OriginalExts = { ".jpg", ".jpeg", ".png" };
        private static readonly (string Suffix, int Max, int Quality)[] Sizes = { ("", 900, 82), ("-card", 480, 78), ("-thumb", 160, 72) };

        public static async Task ApplyAsync(AppDbContext db, IHostEnvironment env, ILogger logger)
        {
            var web = (env as IWebHostEnvironment)?.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
            var seed = Path.Combine(env.ContentRootPath, "Data", "Seed", "catalog.json");
            if (!File.Exists(seed) || !Directory.Exists(web)) return;
            var dir = Path.Combine(web, "assets", "products");
            int withFile = 0, without = 0, assigned = 0;
            try
            {
                Directory.CreateDirectory(dir);
                using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(seed));
                foreach (var p in doc.RootElement.GetProperty("products").EnumerateArray())
                {
                    var key = p.TryGetProperty("Key", out var k) ? k.GetString() : null;
                    if (key is null || !SafeKey.IsMatch(key)) continue;
                    var hint = p.TryGetProperty("Image", out var im) && im.ValueKind == JsonValueKind.String ? im.GetString() : null;
                    var src = FindSource(web, dir, key, hint);
                    if (src is null) { without++; continue; }
                    if (!await EnsureVariantsAsync(src, dir, key, logger)) continue;
                    withFile++;
                    var url = $"/assets/products/{key}.webp";
                    assigned += await db.Database.ExecuteSqlInterpolatedAsync(
                        $"UPDATE dbo.db_Products SET MainImageUrl = {url} WHERE Slug = {key} AND (MainImageUrl IS NULL OR MainImageUrl = N'')");
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Không nạp được ảnh sản phẩm từ seed (bỏ qua, ứng dụng vẫn chạy).");
                return;
            }
            logger.LogInformation("Ảnh sản phẩm: {With} sản phẩm có file ảnh ({Assigned} sản phẩm vừa được gán ảnh), {Without} sản phẩm dùng ảnh thay thế theo danh mục.", withFile, assigned, without);
        }

        /// <summary>Ưu tiên file gốc người dùng đặt trong assets/products, rồi bản .webp đã có sẵn, cuối cùng là đường dẫn gợi ý trong catalog.json.</summary>
        private static string? FindSource(string web, string dir, string key, string? hint)
        {
            foreach (var e in OriginalExts) { var f = Path.Combine(dir, key + e); if (File.Exists(f)) return f; }
            var w = Path.Combine(dir, key + ".webp"); if (File.Exists(w)) return w;
            if (!string.IsNullOrWhiteSpace(hint))
            {
                var full = Path.GetFullPath(Path.Combine(web, hint.TrimStart('/', '\\')));
                if (full.StartsWith(Path.GetFullPath(web) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && File.Exists(full)) return full;   // không cho thoát khỏi wwwroot
            }
            return null;
        }

        private static async Task<bool> EnsureVariantsAsync(string src, string dir, string key, ILogger logger)
        {
            try
            {
                var srcTime = File.GetLastWriteTimeUtc(src);
                var isDetail = string.Equals(Path.GetFileName(src), key + ".webp", StringComparison.OrdinalIgnoreCase);   // chính file .webp là bản chi tiết
                var todo = Sizes.Where(s => !(isDetail && s.Suffix == ""))
                    .Where(s => { var o = Path.Combine(dir, key + s.Suffix + ".webp"); return !File.Exists(o) || File.GetLastWriteTimeUtc(o) < srcTime; }).ToList();
                if (todo.Count == 0) return true;
                using var image = await Image.LoadAsync(src);
                image.Mutate(x => x.AutoOrient());
                foreach (var (suffix, max, quality) in todo)
                {
                    using var v = image.Clone(c => { if (image.Width > max || image.Height > max) c.Resize(new ResizeOptions { Size = new Size(max, max), Mode = ResizeMode.Max }); });
                    await v.SaveAsync(Path.Combine(dir, key + suffix + ".webp"), new WebpEncoder { Quality = quality });
                }
                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Không tạo được ảnh WebP cho sản phẩm {Key} từ {Src}.", key, Path.GetFileName(src));
                return false;
            }
        }
    }
}
