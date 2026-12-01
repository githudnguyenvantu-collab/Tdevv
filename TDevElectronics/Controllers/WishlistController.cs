using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TDevElectronics.Services;

namespace TDevElectronics.Controllers
{
    /// <summary>
    /// Yêu thích lưu CSDL cho khách đã đăng nhập (wishlist-sync.js gọi). Khách vãng lai vẫn dùng localStorage như cũ.
    /// Mọi POST có ValidateAntiForgeryToken (header RequestVerificationToken); sản phẩm được tra theo khóa ở server, không tin dữ liệu khác từ trình duyệt.
    /// </summary>
    [Authorize(Roles = "Customer")]
    [Route("Wishlist")]
    public class WishlistController : Controller
    {
        public sealed class SetModel { public string? Key { get; set; } public bool On { get; set; } }
        public sealed class MergeModel { public List<string>? Keys { get; set; } }

        private readonly IWishlistService _wl;
        public WishlistController(IWishlistService wl) { _wl = wl; }
        private int Me => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        [HttpGet("Data")]
        public async Task<IActionResult> Data() => Json(new { ok = true, keys = await _wl.GetKeysAsync(Me) });

        [HttpPost("Set"), ValidateAntiForgeryToken]
        public async Task<IActionResult> Set([FromBody] SetModel? m)
        {
            if (m is null || string.IsNullOrWhiteSpace(m.Key)) return BadRequest(new { ok = false });
            return Json(new { ok = true, keys = await _wl.SetAsync(Me, m.Key, m.On) });
        }

        [HttpPost("Merge"), ValidateAntiForgeryToken]
        public async Task<IActionResult> Merge([FromBody] MergeModel? m) =>
            Json(new { ok = true, keys = await _wl.MergeAsync(Me, m?.Keys ?? new List<string>()) });
    }
}
