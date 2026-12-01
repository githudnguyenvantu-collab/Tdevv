# Chatbot AI cho TDev Electronics

Chatbot gọi một mô hình AI thật qua server (`POST /Chatbot/Ask`). AI có "công cụ" để tìm sản phẩm, thêm giỏ hàng, mở trang,
xem/hủy đơn, gửi yêu cầu báo giá (khách) và quản lý đơn/báo giá/sản phẩm (admin). Nếu AI chưa cấu hình hoặc lỗi, chatbot tự quay về
trả lời theo từ khóa như cũ.

## 1. Chọn nhà cung cấp AI (sửa mục `Ai` trong appsettings.json)

| Nhà cung cấp | BaseUrl | Model (ví dụ) | Ghi chú |
|---|---|---|---|
| OpenAI | https://api.openai.com/v1 | gpt-4o-mini | cần API key trả phí |
| Google Gemini | https://generativelanguage.googleapis.com/v1beta/openai | gemini-2.0-flash | có gói miễn phí giới hạn |
| Groq | https://api.groq.com/openai/v1 | llama-3.3-70b-versatile | có gói miễn phí giới hạn |
| OpenRouter | https://openrouter.ai/api/v1 | tên model bất kỳ trên OpenRouter | nhiều model, trong đó có Claude |
| Ollama (chạy trên máy bạn) | http://localhost:11434/v1 | qwen2.5 hoặc llama3.1 | miễn phí, không cần key, model phải hỗ trợ tool calling |

Tên model thay đổi theo thời gian, hãy xem danh sách model hiện tại của nhà cung cấp. Model phải hỗ trợ "function/tool calling".

## 2. Đặt API key (KHÔNG ghi vào appsettings.json rồi đẩy lên GitHub)

Cách 1, user-secrets (khuyên dùng khi chạy local):

    cd TDevElectronics
    dotnet user-secrets set "Ai:ApiKey" "KEY_CUA_BAN"

Cách 2, biến môi trường: đặt `Ai__ApiKey` (hai dấu gạch dưới).

Khởi động lại ứng dụng. Với Ollama không cần key.

## 3. Cách an toàn hoạt động

- Quyền (khách/admin) lấy từ cookie đăng nhập ở server. AI không thể tự nâng quyền; công cụ admin chỉ có với tài khoản Admin.
- Khách chỉ xem/hủy được đơn của chính mình.
- Mọi thao tác ghi dữ liệu (yêu cầu hủy, gửi báo giá, đổi trạng thái đơn, sửa giá/tồn kho...) phải qua xác nhận: AI hỏi lại, và server chỉ chạy
  khi người dùng trả lời "đồng ý/ok/yes..." ở tin nhắn kế tiếp.
- Không có công cụ xóa dữ liệu. Giới hạn 15 câu hỏi/phút mỗi người.

## 4. Thêm khả năng mới cho AI

Mở `Services/Ai/AiToolbox.cs`: thêm một dòng vào mảng `All` (tên, mô tả, quyền `public|user|admin`, có ghi dữ liệu hay không, JSON schema tham số)
và một `case` trong `ExecuteAsync` gọi service tương ứng.
