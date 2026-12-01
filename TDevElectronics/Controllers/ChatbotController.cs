using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using TDevElectronics.Helpers;
using TDevElectronics.Services;
using TDevElectronics.Services.Ai;

namespace TDevElectronics.Controllers
{
    /// <summary>
    /// Trả JSON cho chatbot khách (Phần việc D, giai đoạn 2).
    /// Config: cài đặt chatbot lưu CSDL. Products(q): danh sách sản phẩm từ CatalogService để chatbot tìm theo tên hoặc hãng
    /// ở mọi trang (kể cả trang không có thẻ sản phẩm như Cart, Checkout, Account). Giai đoạn 2 đổi sang CatalogService của B.
    /// </summary>
    [Route("Chatbot")]
    public class ChatbotController : Controller
    {
        private readonly ICatalogService _catalog;
        private readonly IChatbotService _bots;
        private readonly IAiAgent _ai;
        private readonly IMemoryCache _cache;
        private readonly ILogger<ChatbotController> _log;
        public ChatbotController(ICatalogService catalog, IChatbotService bots, IAiAgent ai, IMemoryCache cache, ILogger<ChatbotController> log)
        { _catalog = catalog; _bots = bots; _ai = ai; _cache = cache; _log = log; }

        public sealed class AskMessage { public string? Role { get; set; } public string? Content { get; set; } }
        public sealed class AskRequest { public List<AskMessage>? Messages { get; set; } public string? Lang { get; set; } }

        // POST /Chatbot/Ask : hỏi mô hình AI (có công cụ). Quyền lấy từ cookie đăng nhập, không lấy từ nội dung gửi lên.
        // Lỗi (chưa cấu hình, hết hạn mức, mạng) trả mã lỗi để chatbot.js quay về trả lời theo từ khóa có sẵn.
        [HttpPost("Ask"), ValidateAntiForgeryToken]
        public async Task<IActionResult> Ask([FromBody] AskRequest? req, CancellationToken ct)
        {
            if (!_ai.IsConfigured) return StatusCode(503, new { ok = false, error = "ai_unavailable" });

            var turns = (req?.Messages ?? new()).Where(m => (m.Role == "user" || m.Role == "assistant") && !string.IsNullOrWhiteSpace(m.Content))
                .Select(m => new ChatTurn(m.Role!, m.Content!.Trim().Length > 1500 ? m.Content.Trim()[..1500] : m.Content.Trim()))
                .TakeLast(14).ToList();
            while (turns.Count > 0 && turns[0].Role != "user") turns.RemoveAt(0);
            if (turns.Count == 0 || turns[^1].Role != "user") return BadRequest(new { ok = false, error = "bad_request" });

            var role = (User.FindFirst(ClaimTypes.Role)?.Value ?? "guest").ToLowerInvariant();
            int? uid = int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var n) ? n : null;
            var user = new AgentUser
            {
                Id = User.Identity?.IsAuthenticated == true ? uid : null,
                Role = User.Identity?.IsAuthenticated == true && (role == "admin" || role == "customer") ? role : "guest",
                Name = User.FindFirst(ClaimTypes.Name)?.Value ?? "",
                Email = User.FindFirst(ClaimTypes.Email)?.Value ?? ""
            };

            // Giới hạn 15 câu/phút cho mỗi người (hoặc mỗi IP) để không đốt hạn mức AI
            var who = user.Id?.ToString() ?? HttpContext.Connection.RemoteIpAddress?.ToString() ?? "anon";
            var counter = _cache.GetOrCreate("ai:rl:" + who, e => { e.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1); return new int[1]; })!;
            if (Interlocked.Increment(ref counter[0]) > 15) return StatusCode(429, new { ok = false, error = "rate_limited" });

            try
            {
                var lang = req?.Lang == "vi" ? "vi" : "en";
                var r = await _ai.RunAsync(user, turns, lang, HttpContext.Session, ct);
                return Json(new
                {
                    ok = true,
                    text = r.Text,
                    actions = r.Actions.Select(a => new { type = a.Type, key = a.Key, qty = a.Qty, name = a.Name, url = a.Url }),
                    prods = r.Products.Select(p => new { k = p.K, n = p.N, b = p.B, p = p.P, u = p.U, i = p.I })
                });
            }
            catch (AiException ex)
            {
                _log.LogWarning("AI chat failed: {Message}", ex.Message);
                return StatusCode(ex.Status is 429 or 503 or 504 ? ex.Status : 502, new { ok = false, error = "ai_failed" });
            }
        }

        // GET /Chatbot/Status : cho biết AI đã được cấu hình chưa (chỉ trả true/false, dùng để kiểm tra nhanh sau khi đặt API key)
        [HttpGet("Status")]
        public IActionResult Status() => Json(new { aiConfigured = _ai.IsConfigured });

        // GET /Chatbot/Config : cài đặt chatbot khách lấy từ CSDL (Admin → Settings → Chatbot)
        [HttpGet("Config")]
        public async Task<IActionResult> Config() => Json((await _bots.GetAsync()).Cust);

        // GET /Chatbot/Products?q=macbook   (bỏ q thì trả toàn bộ, tối đa 60 sản phẩm)
        [HttpGet("Products")]
        public async Task<IActionResult> Products(string? q)
        {
            var list = await _catalog.SearchAsync(new CatalogQuery(q));
            return Json(list.Take(60).Select(p => new
            {
                k = p.Key,                       // khóa sản phẩm, chatbot mở /Product/Detail/{k}
                n = p.Name,
                b = p.Brand.ToUpperInvariant(),
                p = p.PriceText,
                d = p.Spec,
                i = ImageUrls.ChatThumb(p.Key, p.ImageUrl, p.CategorySlug)
            }));
        }
    }
}