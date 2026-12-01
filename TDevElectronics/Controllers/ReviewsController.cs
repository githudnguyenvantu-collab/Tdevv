using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TDevElectronics.Models.ViewModels;
using TDevElectronics.Services;

namespace TDevElectronics.Controllers
{
    /// <summary>
    /// Đánh giá sản phẩm. Xem (GET Data) ai cũng được; viết, sửa, xóa, nhập đánh giá cũ chỉ dành cho khách đã đăng nhập.
    /// Server kiểm tra lại quyền viết (đã có đơn hàng chưa hủy chứa sản phẩm, không cần đã giao), điểm 1 đến 5 và độ dài bình luận. Mọi POST có ValidateAntiForgeryToken.
    /// </summary>
    [Route("Reviews")]
    public class ReviewsController : Controller
    {
        public sealed class SaveModel { public string? Key { get; set; } public int Rating { get; set; } public string? Comment { get; set; } }
        public sealed class DeleteModel { public string? Key { get; set; } }
        public sealed class ImportItem { public string? Key { get; set; } public int Rating { get; set; } public string? Comment { get; set; } }
        public sealed class ImportModel { public List<ImportItem>? Items { get; set; } }

        private readonly IReviewService _reviews;
        public ReviewsController(IReviewService reviews) { _reviews = reviews; }

        private int? MeId => User.Identity?.IsAuthenticated == true && int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var n) ? n : null;
        private string? MeRole => User.Identity?.IsAuthenticated == true ? User.FindFirst(ClaimTypes.Role)?.Value : null;

        private static object Shape(ReviewsDto d) => new
        {
            ok = true, key = d.Key, avg = d.Avg, count = d.Count, dist = d.Dist, canReview = d.CanReview, reason = d.Reason,
            myRating = d.MyRating, myComment = d.MyComment,
            items = d.Items.Select(i => new { id = i.Id, name = i.Name, rating = i.Rating, comment = i.Comment, date = i.Date, mine = i.Mine, hidden = i.Hidden })
        };

        // GET /Reviews/Data?key=
        [HttpGet("Data")]
        public async Task<IActionResult> Data(string? key)
        {
            if (string.IsNullOrWhiteSpace(key) || key.Length > 80) return NotFound(new { ok = false });
            var d = await _reviews.GetAsync(key.Trim(), MeId, MeRole);
            if (d is null) return NotFound(new { ok = false });
            Response.Headers.CacheControl = "no-store";
            return Json(Shape(d));
        }

        [Authorize(Roles = "Customer"), HttpPost("Save"), ValidateAntiForgeryToken]
        public async Task<IActionResult> Save([FromBody] SaveModel? m)
        {
            if (m is null || string.IsNullOrWhiteSpace(m.Key)) return BadRequest(new { ok = false, message = "Product not found." });
            var key = m.Key.Trim();
            var r = await _reviews.SaveAsync(MeId!.Value, key, m.Rating, m.Comment);
            if (!r.Ok) return Json(new { ok = false, message = r.Message });
            var d = await _reviews.GetAsync(key, MeId, MeRole);
            return Json(new { ok = true, message = r.Message, data = d is null ? null : Shape(d) });
        }

        [Authorize(Roles = "Customer"), HttpPost("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete([FromBody] DeleteModel? m)
        {
            if (m is null || string.IsNullOrWhiteSpace(m.Key)) return BadRequest(new { ok = false, message = "Product not found." });
            var key = m.Key.Trim();
            var r = await _reviews.DeleteAsync(MeId!.Value, key);
            if (!r.Ok) return Json(new { ok = false, message = r.Message });
            var d = await _reviews.GetAsync(key, MeId, MeRole);
            return Json(new { ok = true, message = r.Message, data = d is null ? null : Shape(d) });
        }

        // POST /Reviews/Import: nhập một lần các đánh giá cũ của chính khách từ localStorage
        [Authorize(Roles = "Customer"), HttpPost("Import"), ValidateAntiForgeryToken]
        public async Task<IActionResult> Import([FromBody] ImportModel? m)
        {
            var items = (m?.Items ?? new()).Take(50).Select(i => new LegacyReview(i.Key, i.Rating, i.Comment)).ToList();
            var n = await _reviews.ImportLegacyAsync(MeId!.Value, items);
            return Json(new { ok = true, imported = n });
        }
    }
}
