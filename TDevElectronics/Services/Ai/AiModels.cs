namespace TDevElectronics.Services.Ai
{
    public sealed record ChatTurn(string Role, string Content);

    /// <summary>Người đang chat, lấy từ cookie đăng nhập ở server (không tin dữ liệu từ trình duyệt).</summary>
    public sealed class AgentUser
    {
        public int? Id { get; init; }
        public string Role { get; init; } = "guest";      // guest | customer | admin
        public string Name { get; init; } = "";
        public string Email { get; init; } = "";
        public bool IsAdmin => Role == "admin" && Id != null;
        public bool IsCustomer => Role == "customer" && Id != null;
    }

    /// <summary>Việc trình duyệt phải làm sau khi nhận câu trả lời (thêm vào giỏ, mở trang).</summary>
    public sealed class ClientAction
    {
        public string Type { get; init; } = "";           // add_to_cart | navigate
        public string? Key { get; init; }
        public int Qty { get; init; } = 1;
        public string? Name { get; init; }
        public string? Url { get; init; }
    }

    public sealed class AgentProduct
    {
        public string K { get; init; } = "";
        public string N { get; init; } = "";
        public string B { get; init; } = "";
        public string P { get; init; } = "";
        public string U { get; init; } = "";
        /// <summary>Ảnh nhỏ của sản phẩm để chatbot hiển thị trong thẻ.</summary>
        public string I { get; init; } = "";
    }

    public sealed class ToolSink
    {
        public List<ClientAction> Actions { get; } = new();
        public List<AgentProduct> Products { get; } = new();
    }

    public sealed class AgentReply
    {
        public string Text { get; set; } = "";
        public List<ClientAction> Actions { get; set; } = new();
        public List<AgentProduct> Products { get; set; } = new();
    }

    public sealed class AiException : Exception
    {
        public int Status { get; }
        public AiException(string message, int status = 502) : base(message) { Status = status; }
    }
}