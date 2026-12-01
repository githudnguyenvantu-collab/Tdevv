namespace TDevElectronics.Services.Ai
{
    /// <summary>
    /// Cấu hình mô hình AI cho chatbot (appsettings.json, mục "Ai"). Dùng chuẩn "OpenAI-compatible chat completions"
    /// nên đổi nhà cung cấp chỉ cần đổi BaseUrl + Model + ApiKey (OpenAI, Gemini, Groq, OpenRouter, Ollama chạy local...).
    /// KHÔNG ghi ApiKey vào file đưa lên GitHub: dùng user-secrets hoặc biến môi trường Ai__ApiKey.
    /// </summary>
    public sealed class AiOptions
    {
        public bool Enabled { get; set; } = true;
        public string BaseUrl { get; set; } = "https://api.openai.com/v1";
        public string ApiKey { get; set; } = "";
        public string Model { get; set; } = "gpt-4o-mini";
        public double Temperature { get; set; } = 0.3;
        /// <summary>Số vòng "AI gọi công cụ → nhận kết quả" tối đa cho một câu hỏi.</summary>
        public int MaxToolRounds { get; set; } = 6;
        public int TimeoutSeconds { get; set; } = 60;

        public bool IsLocal => Uri.TryCreate(BaseUrl, UriKind.Absolute, out var u) && u.IsLoopback;
        public bool IsConfigured => Enabled && !string.IsNullOrWhiteSpace(BaseUrl) && !string.IsNullOrWhiteSpace(Model)
            && (!string.IsNullOrWhiteSpace(ApiKey) || IsLocal);
    }
}
