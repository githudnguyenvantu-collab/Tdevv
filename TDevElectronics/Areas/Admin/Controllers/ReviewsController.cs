using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TDevElectronics.Services;

namespace TDevElectronics.Areas.Admin.Controllers
{
    /// <summary>Duyệt đánh giá sản phẩm: lọc, ẩn/hiện, xóa. Ẩn một đánh giá thì điểm trung bình và số đánh giá của sản phẩm được tính lại ngay.</summary>
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ReviewsController : Controller
    {
        private const int PageSize = 15;
        private readonly IReviewService _reviews;
        public ReviewsController(IReviewService reviews) { _reviews = reviews; }

        // GET /Admin/Reviews?status=&keyword=&page=
        public async Task<IActionResult> Index(string? status, string? keyword, int page = 1) =>
            View(await _reviews.AdminSearchAsync(status, keyword, page, PageSize));

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SetStatus(int id, string status, string? returnUrl)
        {
            var r = await _reviews.AdminSetStatusAsync(id, status);
            TempData[r.Ok ? "Success" : "Error"] = r.Message;
            return Back(returnUrl);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string? returnUrl)
        {
            var r = await _reviews.AdminDeleteAsync(id);
            TempData[r.Ok ? "Success" : "Error"] = r.Message;
            return Back(returnUrl);
        }

        private IActionResult Back(string? returnUrl) =>
            !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }
}
