using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using TDevElectronics.Data;
using TDevElectronics.Helpers;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Services.Ai
{
    /// <summary>
    /// Bộ công cụ AI được phép gọi. Mỗi công cụ gọi thẳng các service có sẵn của dự án nên mọi luật nghiệp vụ (tồn kho, quyền hủy đơn,
    /// trạng thái hợp lệ...) vẫn do service kiểm tra. Quyền (khách/admin) được kiểm tra Ở ĐÂY theo cookie đăng nhập, không theo lời AI.
    /// Công cụ ghi dữ liệu (Write) bắt buộc qua bước xác nhận: lần gọi đầu chỉ lưu "đang chờ", chỉ chạy khi NGƯỜI DÙNG trả lời đồng ý ở lượt sau.
    /// Muốn AI làm thêm việc gì: thêm một dòng vào All + một case trong ExecuteAsync.
    /// </summary>
    public sealed class AiToolbox
    {
        private sealed record ToolDef(string Name, string Desc, string Access, bool Write, string Schema);

        private const string NoArgs = """{"type":"object","properties":{}}""";

        private static readonly ToolDef[] All =
        {
            // ---- ai cũng dùng được ----
            new("search_products", "Search the store catalogue by short keywords (product name, brand, type). Returns up to 8 products with price in VND and stock.", "public", false,
                """{"type":"object","properties":{"query":{"type":"string","description":"Short keywords, e.g. 'macbook' or 'tai nghe'"},"category":{"type":"string","description":"Optional category slug or name"},"max_price_vnd":{"type":"number"},"in_stock_only":{"type":"boolean"}}}"""),
            new("get_product", "Get full details of one product: specs, highlights, delivery, warranty, stock and bulk price tiers.", "public", false,
                """{"type":"object","properties":{"sku":{"type":"string","description":"SKU or key from search_products"}},"required":["sku"]}"""),
            new("add_to_cart", "Add a product to the shopper's cart (done in their browser right after your reply).", "public", false,
                """{"type":"object","properties":{"sku":{"type":"string"},"quantity":{"type":"integer","minimum":1,"maximum":99}},"required":["sku"]}"""),
            new("open_page", "Navigate the user's browser to a page of the site.", "public", false,
                """{"type":"object","properties":{"page":{"type":"string","enum":["home","shop","cart","checkout","account","orders","quotes","quote_request","business_buying","support","admin_dashboard","admin_orders","admin_products","admin_quotes","admin_users","admin_settings"]}},"required":["page"]}"""),

            new("get_store_info", "Get the store's own policies and facts: support hours and contact, delivery, returns, warranty, invoices, cancellation, quotes and business pricing, payment, privacy, about, plus the FAQ answers the store admin wrote. Call this before answering ANY non-product question about the store.", "public", false, NoArgs),

            // ---- khách đã đăng nhập ----
            new("my_orders", "List the signed-in customer's recent orders with status.", "user", false, NoArgs),
            new("my_order_detail", "Details of one of the signed-in customer's own orders.", "user", false,
                """{"type":"object","properties":{"order_code":{"type":"string","description":"e.g. TD-1064"}},"required":["order_code"]}"""),
            new("request_cancel_order", "Send a cancellation request for the customer's own order (admin must approve). Needs user confirmation.", "user", true,
                """{"type":"object","properties":{"order_code":{"type":"string"},"reason":{"type":"string","description":"At least 5 characters"}},"required":["order_code","reason"]}"""),
            new("my_quotes", "List the signed-in customer's quote requests (RFQ) and their status.", "user", false, NoArgs),
            new("create_quote_request", "Submit a bulk quote request (RFQ) for the signed-in customer. Needs user confirmation. Collect company, project, contact, email and products first.", "user", true,
                """{"type":"object","properties":{"company":{"type":"string"},"project":{"type":"string"},"contact":{"type":"string"},"email":{"type":"string"},"phone":{"type":"string"},"notes":{"type":"string"},"lines":{"type":"array","items":{"type":"object","properties":{"sku":{"type":"string"},"quantity":{"type":"integer","minimum":1}},"required":["sku","quantity"]}}},"required":["company","project","contact","email","lines"]}"""),

            // ---- admin ----
            new("admin_dashboard", "Store overview: order counts by status, pending cancel requests, quotes waiting, low-stock products.", "admin", false, NoArgs),
            new("admin_list_orders", "List/search orders. status: Pending, Processing, Shipped, Delivered or Cancelled.", "admin", false,
                """{"type":"object","properties":{"status":{"type":"string"},"keyword":{"type":"string","description":"order code, customer name or email"},"cancel_requests_only":{"type":"boolean"},"limit":{"type":"integer","maximum":20}}}"""),
            new("admin_get_order", "Full details of any order.", "admin", false,
                """{"type":"object","properties":{"order_code":{"type":"string"}},"required":["order_code"]}"""),
            new("admin_update_order_status", "Change an order's status (Pending, Processing, Shipped, Delivered). Needs confirmation.", "admin", true,
                """{"type":"object","properties":{"order_code":{"type":"string"},"status":{"type":"string","enum":["Pending","Processing","Shipped","Delivered"]}},"required":["order_code","status"]}"""),
            new("admin_cancel_order", "Cancel an order directly with a reason. Needs confirmation.", "admin", true,
                """{"type":"object","properties":{"order_code":{"type":"string"},"reason":{"type":"string"}},"required":["order_code","reason"]}"""),
            new("admin_approve_cancel", "Approve a customer's cancellation request. Needs confirmation.", "admin", true,
                """{"type":"object","properties":{"order_code":{"type":"string"}},"required":["order_code"]}"""),
            new("admin_reject_cancel", "Reject a customer's cancellation request with a reason. Needs confirmation.", "admin", true,
                """{"type":"object","properties":{"order_code":{"type":"string"},"reason":{"type":"string"}},"required":["order_code","reason"]}"""),
            new("admin_list_quotes", "List quote requests, optionally by status (Pending, Under review, Quoted, Accepted, Archived).", "admin", false,
                """{"type":"object","properties":{"status":{"type":"string"},"limit":{"type":"integer","maximum":20}}}"""),
            new("admin_update_quote_status", "Change a quote's status. Needs confirmation.", "admin", true,
                """{"type":"object","properties":{"quote_code":{"type":"string","description":"e.g. Q-2084"},"status":{"type":"string","enum":["Pending","Under review","Quoted","Accepted","Archived"]}},"required":["quote_code","status"]}"""),
            new("admin_list_products", "List products including hidden ones. filter: all, low (low stock) or hidden.", "admin", false,
                """{"type":"object","properties":{"query":{"type":"string"},"filter":{"type":"string","enum":["all","low","hidden"]},"limit":{"type":"integer","maximum":20}}}"""),
            new("admin_update_product", "Update a product's retail price (VND), stock quantity or visibility. Needs confirmation.", "admin", true,
                """{"type":"object","properties":{"sku":{"type":"string"},"price_vnd":{"type":"number"},"stock":{"type":"integer","minimum":0},"is_active":{"type":"boolean"}},"required":["sku"]}"""),
        };

        private static readonly Regex OrderCodeRe = new(@"^TD-\d{1,9}$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex QuoteCodeRe = new(@"^Q-\d{1,9}$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        // Người dùng phải trả lời đồng ý ở lượt sau thì thao tác ghi mới chạy
        private static readonly Regex AffirmRe = new(
            @"^\s*(?:ok|okay|yes|y|yeah|yep|sure|confirm|confirmed|go ahead|do it|đồng ý|dong y|có|co|vâng|vang|ừ|được|duoc|xác nhận|xac nhan|chắc chắn|chac chan|làm đi|lam di|tiến hành|tien hanh)(?=[\s.!,]|$)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        // Chỉ coi là "đồng ý" khi tin nhắn ngắn, bắt đầu bằng lời đồng ý và không phải câu hỏi hay có từ phủ định/điều kiện.
        // Tránh trường hợp "được không?", "ok nhưng đừng hủy" bị hiểu là xác nhận.
        private static readonly Regex NotYesRe = new(
            @"[?？]|\b(?:không|khong|đừng|dung|chưa|chua|nhưng|nhung|thôi|thoi|no|not|don't|dont|but|stop|wait|cancel that|hủy bỏ|huy bo)\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static bool IsClearYes(string? msg)
        {
            msg = (msg ?? "").Trim();
            return msg.Length is > 0 and <= 40 && AffirmRe.IsMatch(msg) && !NotYesRe.IsMatch(msg);
        }

        private static readonly Dictionary<string, string> Pages = new()
        {
            ["home"] = "/",
            ["shop"] = "/Shop",
            ["cart"] = "/Cart",
            ["checkout"] = "/Checkout",
            ["account"] = "/Account",
            ["orders"] = "/Account",
            ["quotes"] = "/Quotes",
            ["quote_request"] = "/Quotes/Rfq",
            ["business_buying"] = "/Home/BusinessBuying",
            ["support"] = "/Home/Support",
            ["admin_dashboard"] = "/Admin/Dashboard",
            ["admin_orders"] = "/Admin/Orders",
            ["admin_products"] = "/Admin/Products",
            ["admin_quotes"] = "/Admin/Quotes",
            ["admin_users"] = "/Admin/Users",
            ["admin_settings"] = "/Admin/Settings"
        };

        private readonly ICatalogService _catalog;
        private readonly IOrderService _orders;
        private readonly IQuoteService _quotes;
        private readonly AppDbContext _db;
        private readonly ILogger<AiToolbox> _log;

        public AiToolbox(ICatalogService catalog, IOrderService orders, IQuoteService quotes, AppDbContext db, ILogger<AiToolbox> log)
        { _catalog = catalog; _orders = orders; _quotes = quotes; _db = db; _log = log; }

        /// <summary>Danh sách công cụ (định dạng OpenAI "tools") mà người dùng này được dùng.</summary>
        public JsonArray Definitions(AgentUser u)
        {
            var arr = new JsonArray();
            foreach (var t in All.Where(t => Allowed(t, u)))
                arr.Add(new JsonObject
                {
                    ["type"] = "function",
                    ["function"] = new JsonObject { ["name"] = t.Name, ["description"] = t.Desc, ["parameters"] = JsonNode.Parse(t.Schema) }
                });
            return arr;
        }

        private static bool Allowed(ToolDef t, AgentUser u) => t.Access switch
        {
            "public" => true,
            "user" => u.IsCustomer,
            "admin" => u.IsAdmin,
            _ => false
        };

        // ---------- tiện ích ----------
        private static string J(object o) => JsonSerializer.Serialize(o);
        private static string Err(string m) => J(new { ok = false, error = m });
        private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
        private static string Vnd(decimal usd) => Money.ToVnd(usd).ToString("N0", Vi) + " ₫";
        private static string VndRaw(decimal vnd) => vnd.ToString("N0", Vi) + " ₫";

        private static string? S(JsonElement a, string k)
        {
            if (a.ValueKind != JsonValueKind.Object || !a.TryGetProperty(k, out var v)) return null;
            return v.ValueKind switch { JsonValueKind.String => v.GetString(), JsonValueKind.Number => v.GetRawText(), JsonValueKind.True => "true", JsonValueKind.False => "false", _ => null };
        }
        private static int? I(JsonElement a, string k) => int.TryParse(S(a, k), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : null;
        private static decimal? D(JsonElement a, string k) => decimal.TryParse(S(a, k), NumberStyles.Number, CultureInfo.InvariantCulture, out var n) ? n : null;
        private static bool? B(JsonElement a, string k) => bool.TryParse(S(a, k), out var b) ? b : null;
        private static string Cut(string? s, int n) { s = (s ?? "").Trim(); return s.Length <= n ? s : s[..n]; }
        private static string? Code(string? s, Regex re) { s = (s ?? "").Trim().ToUpperInvariant(); return re.IsMatch(s) ? s : null; }

        /// <summary>
        /// Cổng xác nhận cho thao tác ghi. Trả null nếu được chạy; ngược lại trả JSON bảo AI hỏi người dùng.
        /// Chỉ cho chạy khi: đã có yêu cầu giống hệt từ LƯỢT TRƯỚC (trong 10 phút) và tin nhắn mới nhất của người dùng là lời đồng ý.
        /// </summary>
        private static string? Gate(ISession session, int turn, string lastUser, string key, string summary)
        {
            var raw = session.GetString("ai.pending");
            if (!string.IsNullOrEmpty(raw))
            {
                try
                {
                    using var d = JsonDocument.Parse(raw);
                    var r = d.RootElement;
                    var same = r.GetProperty("key").GetString() == key;
                    var prevTurn = r.GetProperty("turn").GetInt32() < turn;
                    var fresh = DateTime.UtcNow - r.GetProperty("at").GetDateTime() < TimeSpan.FromMinutes(10);
                    if (same && prevTurn && fresh)
                    {
                        if (IsClearYes(lastUser)) { session.Remove("ai.pending"); return null; }
                        return J(new { status = "waiting_for_user_confirmation", instruction = "The user has not clearly confirmed yet. Ask again and wait for a clear yes." });
                    }
                }
                catch { /* bản ghi hỏng: bỏ qua, tạo lại bên dưới */ }
            }
            session.SetString("ai.pending", J(new { key, turn, at = DateTime.UtcNow }));
            return J(new
            {
                status = "confirmation_required",
                action = summary,
                instruction = "Do NOT perform this yet. Tell the user exactly what will happen and ask them to confirm. Only after the user replies yes in their NEXT message, call this same tool again with the same arguments."
            });
        }

        // ---------- thực thi ----------
        public async Task<string> ExecuteAsync(string name, JsonElement a, AgentUser u, ToolSink sink, ISession session, int turn, string lastUser)
        {
            var def = All.FirstOrDefault(t => t.Name == name);
            if (def is null) return Err("Unknown tool.");
            if (!Allowed(def, u))
                return Err(def.Access == "user" ? (u.IsAdmin ? "This action is only for customer accounts." : "The user must sign in to a customer account first.") : "Not allowed.");
            try
            {
                switch (name)
                {
                    case "search_products":
                        {
                            string[]? cats = null;
                            var cat = S(a, "category");
                            if (!string.IsNullOrWhiteSpace(cat))
                            {
                                var c = await _catalog.FindCategoryAsync(cat);
                                if (c != null) cats = new[] { c.Slug };
                            }
                            var maxVnd = D(a, "max_price_vnd");
                            var list = await _catalog.SearchAsync(new CatalogQuery(S(a, "query"), cats, null, null,
                                maxVnd is > 0 ? Money.ToUsd(maxVnd.Value) : null, B(a, "in_stock_only") == true));
                            var top = list.Take(8).ToList();
                            foreach (var p in top.Take(3))
                                if (!sink.Products.Any(x => x.K == p.Key))
                                    sink.Products.Add(new AgentProduct { K = p.Key, N = p.Name, B = p.Brand.ToUpperInvariant(), P = Vnd(p.BasePrice), U = "/Product/Detail/" + Uri.EscapeDataString(p.Sku), I = ImageUrls.ChatThumb(p.Key, p.ImageUrl, p.CategorySlug) });
                            return J(new
                            {
                                ok = true,
                                total_found = list.Count,
                                products = top.Select(p => new { sku = p.Sku, key = p.Key, name = p.Name, brand = p.Brand, category = p.CategoryName, price = Vnd(p.BasePrice), stock = p.Stock, summary = p.Spec, url = "/Product/Detail/" + Uri.EscapeDataString(p.Sku) })
                            });
                        }
                    case "get_product":
                        {
                            var p = await _catalog.FindProductAsync(S(a, "sku"));
                            if (p is null) return Err("Product not found.");
                            return J(new
                            {
                                ok = true,
                                sku = p.Sku,
                                key = p.Key,
                                name = p.Name,
                                brand = p.Brand,
                                category = p.CategoryName,
                                price = Vnd(p.BasePrice),
                                stock = p.Stock,
                                description = Cut(p.Description, 400),
                                highlights = p.Highlights.Take(6),
                                specs = p.Specs.Take(12).Select(s => $"{s.Label}: {s.Value}"),
                                delivery = p.Delivery.Take(4),
                                warranty = p.Warranty,
                                bulk_tiers = p.Tiers.OrderBy(t => t.MinQty).Select(t => new { from_qty = t.MinQty, unit_price = Vnd(t.Unit) }),
                                url = "/Product/Detail/" + Uri.EscapeDataString(p.Sku)
                            });
                        }
                    case "add_to_cart":
                        {
                            var p = await _catalog.FindProductAsync(S(a, "sku"));
                            if (p is null) return Err("Product not found.");
                            if (p.Stock <= 0) return Err("This product is out of stock.");
                            var q = Math.Clamp(I(a, "quantity") ?? 1, 1, Math.Min(99, p.Stock));
                            sink.Actions.Add(new ClientAction { Type = "add_to_cart", Key = p.Key, Qty = q, Name = p.Name });
                            return J(new { ok = true, message = $"Added {q} x {p.Name} to the user's cart.", cart_url = "/Cart" });
                        }
                    case "open_page":
                        {
                            var page = S(a, "page") ?? "";
                            if (!Pages.TryGetValue(page, out var url)) return Err("Unknown page.");
                            if (page.StartsWith("admin_") && !u.IsAdmin) return Err("Not allowed.");
                            sink.Actions.Add(new ClientAction { Type = "navigate", Url = url });
                            return J(new { ok = true, message = "The browser will open that page.", url });
                        }

                    case "get_store_info":
                        {
                            var faqs = await _db.ChatbotFaqs.AsNoTracking()
                                .Where(f => f.Kind == ChatbotKind.Customer).OrderBy(f => f.SortOrder).ToListAsync();
                            return J(new
                            {
                                ok = true,
                                topics = StoreKnowledge.All.Select(t => new { id = t.Id, title = t.Title, info = t.Text }),
                                admin_faq = faqs.Select(f => new { keywords = f.Keywords, answer = f.Answer })
                            });
                        }

                    // ----- khách -----
                    case "my_orders":
                        {
                            var rows = await _orders.GetForUserAsync(u.Id!.Value);
                            return J(new
                            {
                                ok = true,
                                orders = rows.Take(10).Select(v => new { code = v.Order.Id, date = v.Order.Date.ToString("yyyy-MM-dd"), items = v.Order.Items, total = Vnd(v.Order.Total), status = v.Status, payment = v.Order.Payment, cancel_requested = v.HasPendingCancel, can_request_cancel = v.CustomerCanCancel })
                            });
                        }
                    case "my_order_detail":
                        {
                            var code = Code(S(a, "order_code"), OrderCodeRe); if (code is null) return Err("Invalid order code (expected TD-1234).");
                            var o = await _orders.GetDetailAsync(code);
                            if (o is null || o.UserId != u.Id) return Err("Order not found in this account.");
                            return J(new
                            {
                                ok = true,
                                code = o.Code,
                                status = o.Status.ToString(),
                                date = o.CreatedAt.ToString("yyyy-MM-dd"),
                                total = Vnd(o.Total),
                                payment_status = o.PaymentStatus,
                                ship_to = o.ShippingAddress,
                                items = o.Items.Select(i => new { product = i.ProductName, qty = i.Quantity, line_total = Vnd(i.LineTotal) }),
                                cancel_reason = o.CancelReason
                            });
                        }
                    case "request_cancel_order":
                        {
                            var code = Code(S(a, "order_code"), OrderCodeRe); if (code is null) return Err("Invalid order code (expected TD-1234).");
                            var reason = Cut(S(a, "reason"), 500);
                            var g = Gate(session, turn, lastUser, $"{name}|{code}|{reason}", $"Send a cancellation request for order {code}. Reason: {reason}");
                            if (g != null) return g;
                            var r = await _orders.RequestCancelAsync(code, u.Id!.Value, reason);
                            return J(new { ok = r.Ok, message = r.Message });
                        }
                    case "my_quotes":
                        {
                            var qs = await _quotes.GetForUserAsync(u.Id!.Value);
                            return J(new { ok = true, quotes = qs.Take(10).Select(q => new { code = q.Code, project = q.ProjectName, status = q.Status.DisplayName(), amount_before_tax = Vnd(q.AmountBeforeTax), date = q.CreatedAt.ToString("yyyy-MM-dd") }) });
                        }
                    case "create_quote_request":
                        {
                            var lines = new List<RfqLineInput>();
                            if (a.TryGetProperty("lines", out var ls) && ls.ValueKind == JsonValueKind.Array)
                                foreach (var l in ls.EnumerateArray().Take(20))
                                {
                                    var p = await _catalog.FindProductAsync(S(l, "sku"));
                                    if (p is null) return Err($"Product '{S(l, "sku")}' not found.");
                                    lines.Add(new RfqLineInput { Sku = p.Sku, Name = p.Name, Qty = Math.Clamp(I(l, "quantity") ?? 1, 1, 100000) });
                                }
                            if (lines.Count == 0) return Err("At least one product is required.");
                            var req = new RfqRequest
                            {
                                Company = Cut(S(a, "company"), 150),
                                Project = Cut(S(a, "project"), 150),
                                Contact = Cut(S(a, "contact"), 100),
                                Email = Cut(S(a, "email"), 150),
                                Phone = Cut(S(a, "phone"), 30),
                                Notes = Cut(S(a, "notes"), 1000),
                                Lines = lines
                            };
                            var summary = $"Submit a quote request for {req.Company} (project '{req.Project}', contact {req.Contact} <{req.Email}>): " + string.Join(", ", lines.Select(l => $"{l.Qty} x {l.Name}"));
                            var g = Gate(session, turn, lastUser, $"{name}|{req.Company}|{string.Join(",", lines.Select(l => l.Sku + "x" + l.Qty))}", summary);
                            if (g != null) return g;
                            var r = await _quotes.SubmitAsync(req, u.Id);
                            return J(new { ok = r.Ok, message = r.Message, quote_code = r.Code });
                        }

                    // ----- admin -----
                    case "admin_dashboard":
                        {
                            var page = await _orders.SearchAsync(new OrderFilter(null, null, false, 1, 1));
                            var low = await _db.Products.CountAsync(p => p.Stock < INotificationService.LowStockBelow);
                            return J(new { ok = true, orders_by_status = page.Counts, quotes_waiting = await _quotes.CountWaitingAsync(), low_stock_products = low });
                        }
                    case "admin_list_orders":
                        {
                            var lim = Math.Clamp(I(a, "limit") ?? 10, 1, 20);
                            var page = await _orders.SearchAsync(new OrderFilter(S(a, "status"), S(a, "keyword"), B(a, "cancel_requests_only") == true, 1, lim));
                            return J(new
                            {
                                ok = true,
                                total = page.Total,
                                orders = page.Items.Select(v => new { code = v.Order.Id, customer = v.Order.Customer, email = v.Order.Email, date = v.Order.Date.ToString("yyyy-MM-dd"), items = v.Order.Items, total = Vnd(v.Order.Total), status = v.Status, payment = v.Order.Payment, cancel_reason = v.CancelReason, cancel_pending = v.HasPendingCancel })
                            });
                        }
                    case "admin_get_order":
                        {
                            var code = Code(S(a, "order_code"), OrderCodeRe); if (code is null) return Err("Invalid order code (expected TD-1234).");
                            var o = await _orders.GetDetailAsync(code);
                            if (o is null) return Err("Order not found.");
                            return J(new
                            {
                                ok = true,
                                code = o.Code,
                                status = o.Status.ToString(),
                                customer = o.CustomerName,
                                email = o.CustomerEmail,
                                phone = o.Phone,
                                date = o.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                                total = Vnd(o.Total),
                                payment_status = o.PaymentStatus,
                                ship_to = o.ShippingAddress,
                                cancel_reason = o.CancelReason,
                                items = o.Items.Select(i => new { sku = i.Sku, product = i.ProductName, qty = i.Quantity, line_total = Vnd(i.LineTotal) })
                            });
                        }
                    case "admin_update_order_status":
                        {
                            var code = Code(S(a, "order_code"), OrderCodeRe); if (code is null) return Err("Invalid order code.");
                            var st = S(a, "status") ?? "";
                            if (!Enum.TryParse<OrderStatus>(st, true, out var os) || os == OrderStatus.Cancelled) return Err("Status must be Pending, Processing, Shipped or Delivered. Use admin_cancel_order to cancel.");
                            var g = Gate(session, turn, lastUser, $"{name}|{code}|{os}", $"Change order {code} to {os}.");
                            if (g != null) return g;
                            var r = await _orders.UpdateStatusAsync(code, os.ToString());
                            return J(new { ok = r.Ok, message = r.Message });
                        }
                    case "admin_cancel_order":
                        {
                            var code = Code(S(a, "order_code"), OrderCodeRe); if (code is null) return Err("Invalid order code.");
                            var reason = Cut(S(a, "reason"), 500);
                            var g = Gate(session, turn, lastUser, $"{name}|{code}|{reason}", $"Cancel order {code} permanently. Reason: {reason}");
                            if (g != null) return g;
                            var r = await _orders.CancelAsync(code, reason, u.Id);
                            return J(new { ok = r.Ok, message = r.Message });
                        }
                    case "admin_approve_cancel":
                        {
                            var code = Code(S(a, "order_code"), OrderCodeRe); if (code is null) return Err("Invalid order code.");
                            var g = Gate(session, turn, lastUser, $"{name}|{code}", $"Approve the cancellation request of order {code} (the order becomes Cancelled).");
                            if (g != null) return g;
                            var r = await _orders.ApproveCancelAsync(code);
                            return J(new { ok = r.Ok, message = r.Message });
                        }
                    case "admin_reject_cancel":
                        {
                            var code = Code(S(a, "order_code"), OrderCodeRe); if (code is null) return Err("Invalid order code.");
                            var reason = Cut(S(a, "reason"), 500);
                            var g = Gate(session, turn, lastUser, $"{name}|{code}|{reason}", $"Reject the cancellation request of order {code}. Reason: {reason}");
                            if (g != null) return g;
                            var r = await _orders.RejectCancelAsync(code, reason);
                            return J(new { ok = r.Ok, message = r.Message });
                        }
                    case "admin_list_quotes":
                        {
                            var all = await _quotes.GetAllAsync();
                            var st = S(a, "status");
                            IEnumerable<Models.Entities.Quote> q = all;
                            if (!string.IsNullOrWhiteSpace(st) && QuoteStatusInfo.TryParseDisplay(st, out var qs)) q = q.Where(x => x.Status == qs);
                            return J(new { ok = true, quotes = q.Take(Math.Clamp(I(a, "limit") ?? 10, 1, 20)).Select(x => new { code = x.Code, company = x.Company, project = x.ProjectName, contact = x.ContactName, status = x.Status.DisplayName(), amount_before_tax = Vnd(x.AmountBeforeTax), date = x.CreatedAt.ToString("yyyy-MM-dd"), note = x.InternalNote }) });
                        }
                    case "admin_update_quote_status":
                        {
                            var code = Code(S(a, "quote_code"), QuoteCodeRe); if (code is null) return Err("Invalid quote code (expected Q-2084).");
                            var st = S(a, "status") ?? "";
                            if (!QuoteStatusInfo.TryParseDisplay(st, out var qs) || !QuoteStatusInfo.AdminChoices.Contains(qs)) return Err("Invalid status.");
                            var g = Gate(session, turn, lastUser, $"{name}|{code}|{qs}", $"Move quote {code} to {qs.DisplayName()}.");
                            if (g != null) return g;
                            var r = await _quotes.UpdateStatusAsync(code, qs.DisplayName());
                            return J(new { ok = r.Ok, message = r.Message });
                        }
                    case "admin_list_products":
                        {
                            var q = _db.Products.AsNoTracking().Include(p => p.BrandRef).AsQueryable();
                            var f = S(a, "filter");
                            if (f == "low") q = q.Where(p => p.Stock < INotificationService.LowStockBelow);
                            else if (f == "hidden") q = q.Where(p => !p.IsActive);
                            var term = (S(a, "query") ?? "").Trim();
                            if (term.Length > 0) q = q.Where(p => p.Name.Contains(term) || p.Sku.Contains(term));
                            var rows = await q.OrderBy(p => p.Name).Take(Math.Clamp(I(a, "limit") ?? 10, 1, 20)).ToListAsync();
                            return J(new { ok = true, products = rows.Select(p => new { sku = p.Sku, name = p.Name, brand = p.Brand, price = VndRaw(p.Price), stock = p.Stock, visible = p.IsActive }) });
                        }
                    case "admin_update_product":
                        {
                            var sku = Cut(S(a, "sku"), 40);
                            var p = await _db.Products.FirstOrDefaultAsync(x => x.Sku == sku);
                            if (p is null) return Err("Product not found.");
                            var price = D(a, "price_vnd"); var stock = I(a, "stock"); var active = B(a, "is_active");
                            if (price is null && stock is null && active is null) return Err("Nothing to change.");
                            if (price is < 0 or > 10_000_000_000m) return Err("Price out of range.");
                            if (stock is < 0 or > 1_000_000) return Err("Stock out of range.");
                            var parts = new List<string>();
                            if (price != null) parts.Add($"price {VndRaw(p.Price)} → {VndRaw(price.Value)}");
                            if (stock != null) parts.Add($"stock {p.Stock} → {stock}");
                            if (active != null) parts.Add(active.Value ? "show on the store" : "hide from the store");
                            var g = Gate(session, turn, lastUser, $"{name}|{sku}|{price}|{stock}|{active}", $"Update product {p.Name} ({sku}): {string.Join(", ", parts)}.");
                            if (g != null) return g;
                            if (price != null) p.Price = Math.Round(price.Value, 0);
                            if (stock != null) p.Stock = stock.Value;
                            if (active != null) p.IsActive = active.Value;
                            p.UpdatedAt = DateTime.UtcNow;
                            await _db.SaveChangesAsync();
                            return J(new { ok = true, message = $"Updated {p.Name}: {string.Join(", ", parts)}." });
                        }
                    default:
                        return Err("Unknown tool.");
                }
            }
            catch (Exception ex)
            {
                _log.LogWarning(ex, "AI tool {Tool} failed", name);
                return Err("The action could not be completed.");
            }
        }
    }
}