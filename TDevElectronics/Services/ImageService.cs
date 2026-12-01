using System.Text.RegularExpressions;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace TDevElectronics.Services
{
    public class ImageService : IImageService
    {
        private static readonly Regex UploadName = new(@"^/uploads/[a-f0-9]{32}\.(jpg|png|webp)$", RegexOptions.Compiled);
        private static readonly string[] Allowed = { ".jpg", ".jpeg", ".png", ".webp" };
        private static readonly HashSet<string> RealFormats = new(StringComparer.OrdinalIgnoreCase) { "JPEG", "PNG", "WEBP" };
        private const long MaxPixels = 40_000_000;   // chặn ảnh "bom giải nén" (kích thước pixel quá lớn dù file nhỏ)

        // Ảnh sản phẩm (chính và phụ) luôn lưu WebP với 3 kích thước: chi tiết 1600 px, thẻ 800 px (đủ nét cho màn hình retina), hình nhỏ 240 px
        private static readonly (string Suffix, int Max, int Quality)[] ProductSizes = { ("", 1600, 90), ("-card", 800, 86), ("-thumb", 240, 80) };

        private readonly IWebHostEnvironment _env;

        public ImageService(IWebHostEnvironment env) => _env = env;

        private string UploadDir => Path.Combine(_env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot"), "uploads");

        public async Task<string> SaveAsync(IFormFile file, ImageKind kind)
        {
            if (file is null || file.Length == 0) throw new ArgumentException("Chưa chọn ảnh.");
            if (file.Length > IImageService.MaxBytes) throw new ArgumentException("Ảnh quá lớn (tối đa 5 MB).");
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!Allowed.Contains(ext)) throw new ArgumentException("Chỉ nhận ảnh JPG, PNG hoặc WebP.");
            Directory.CreateDirectory(UploadDir);

            return kind is ImageKind.Main or ImageKind.Gallery
                ? await SaveProductAsync(file)
                : await SaveSingleAsync(file, ext, kind);
        }

        /// <summary>Kiểm tra theo NỘI DUNG thật: đúng là JPEG, PNG hoặc WebP và không quá lớn về số pixel (không tin phần mở rộng tên file).</summary>
        private static async Task CheckContentAsync(Stream input)
        {
            ImageInfo info;
            try { info = await Image.IdentifyAsync(input); }
            catch (Exception) { throw new ArgumentException("File không phải ảnh hợp lệ."); }
            var fmt = info.Metadata.DecodedImageFormat?.Name;
            if (fmt is null || !RealFormats.Contains(fmt)) throw new ArgumentException("Chỉ nhận ảnh JPG, PNG hoặc WebP.");
            if ((long)info.Width * info.Height > MaxPixels) throw new ArgumentException("Ảnh có kích thước pixel quá lớn.");
            input.Position = 0;
        }

        private static Image Fit(Image src, int max) => src.Clone(c =>
        {
            if (src.Width > max || src.Height > max)       // không phóng to ảnh nhỏ
                c.Resize(new ResizeOptions { Size = new Size(max, max), Mode = ResizeMode.Max });
        });

        private async Task<string> SaveProductAsync(IFormFile file)
        {
            var id = Guid.NewGuid().ToString("N");
            var written = new List<string>();
            try
            {
                await using var input = file.OpenReadStream();
                await CheckContentAsync(input);
                using var image = await Image.LoadAsync(input);
                image.Mutate(x => x.AutoOrient());
                foreach (var (suffix, max, quality) in ProductSizes)
                {
                    using var v = Fit(image, max);
                    var path = Path.Combine(UploadDir, id + suffix + ".webp");
                    written.Add(path);
                    await v.SaveAsync(path, new WebpEncoder { Quality = quality });
                }
            }
            catch (Exception ex)
            {
                foreach (var p in written) try { if (File.Exists(p)) File.Delete(p); } catch (IOException) { }
                if (ex is ArgumentException) throw;
                throw new ArgumentException("File không phải ảnh hợp lệ.");
            }
            return "/uploads/" + id + ".webp";
        }

        /// <summary>Banner danh mục và ảnh đại diện: giữ một bản, định dạng như file gốc.</summary>
        private async Task<string> SaveSingleAsync(IFormFile file, string ext, ImageKind kind)
        {
            var max = kind switch { ImageKind.Banner => 2400, _ => 256 };
            var outExt = ext == ".jpeg" ? ".jpg" : ext;
            var name = Guid.NewGuid().ToString("N") + outExt;
            var path = Path.Combine(UploadDir, name);
            try
            {
                await using var input = file.OpenReadStream();
                await CheckContentAsync(input);
                using var image = await Image.LoadAsync(input);   // đọc theo nội dung thật, không tin phần mở rộng
                image.Mutate(x => x.AutoOrient().Resize(new ResizeOptions { Size = new Size(max, max), Mode = ResizeMode.Max }));
                IImageEncoder enc = outExt switch
                {
                    ".png" => new PngEncoder(),
                    ".webp" => new WebpEncoder { Quality = 90 },
                    _ => new JpegEncoder { Quality = 90 }
                };
                await image.SaveAsync(path, enc);
            }
            catch (Exception ex)
            {
                if (File.Exists(path)) File.Delete(path);
                if (ex is ArgumentException) throw;
                throw new ArgumentException("File không phải ảnh hợp lệ.");
            }
            return "/uploads/" + name;
        }

        public void Delete(string? url)
        {
            if (string.IsNullOrEmpty(url) || !UploadName.IsMatch(url)) return;
            var name = Path.GetFileName(url);
            var files = new List<string> { name };
            if (name.EndsWith(".webp", StringComparison.Ordinal))      // ảnh sản phẩm có thêm bản thẻ và bản nhỏ
            {
                var stem = name[..^5];
                files.Add(stem + "-card.webp"); files.Add(stem + "-thumb.webp");
            }
            foreach (var f in files)
            {
                var path = Path.Combine(UploadDir, f);
                try { if (File.Exists(path)) File.Delete(path); } catch (IOException) { /* file đang bị khóa: bỏ qua */ }
            }
        }
    }
}
