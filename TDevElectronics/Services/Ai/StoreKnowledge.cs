namespace TDevElectronics.Services.Ai
{
    /// <summary>
    /// Kiến thức cố định của cửa hàng (chính sách, giờ hỗ trợ, báo giá...) lấy từ các trang Support, About, Terms, Privacy, Business buying.
    /// AI đọc qua công cụ get_store_info nên không còn phải ghi cứng trong prompt. Khi nội dung các trang đó đổi, sửa ở đây cho khớp
    /// (hoặc thêm cặp hỏi đáp ở Admin → Settings → Chatbot, các cặp đó cũng được gửi kèm cho AI).
    /// </summary>
    public static class StoreKnowledge
    {
        public sealed record Topic(string Id, string Title, string Text);

        public static readonly Topic[] All =
        {
            new("support_contact", "Support, contact and opening hours",
                "Support is available Monday to Friday, 9:00-18:00 (closed Saturday and Sunday). Email: support@tdev.com, replies within one business day. " +
                "Phone: +1 (415) 555-0100 (Monday to Friday, 9:00-18:00). Office: TDev Electronics, Vinh City, Nghe An, Vietnam; customers are welcome to visit, see devices in person or talk through a larger order. " +
                "Support page: /Home/Support"),
            new("delivery_returns", "Delivery and returns",
                "Delivery is free on business orders and everything arrives in one coordinated delivery. " +
                "Unused items can be returned within 30 days: contact support with the order number and the team will guide the customer."),
            new("warranty_genuine", "Warranty and genuine products",
                "Every device comes from an authorised supplier and includes the manufacturer warranty. Extended cover is available on request."),
            new("orders_invoices_cancel", "Orders, invoices and cancellation",
                "To cancel an order: open My account (/Account), choose the order and send a cancel request; the order is cancelled once TDev approves it. " +
                "Business orders include tax invoices, and the customer's account specialist can help with orders, invoices, quotes and purchase orders."),
            new("quotes_business", "Quotes and business buying",
                "Business customers can request a bulk quote (RFQ) at /Quotes/Rfq with the devices, quantities and target delivery date; a tailored itemised quote is sent within one business day. " +
                "Team pricing starts from 10 units and improves at 25+ units (up to 12% volume savings); 1-9 units use standard retail pricing. " +
                "Accepted quotes can be paid by card, bank transfer or Net 30 invoice with a purchase order. A quote is valid until the date shown on it, and accepting a quote creates a binding order. " +
                "More: /Home/BusinessBuying. Signed-in customers can view their quotes at /Quotes."),
            new("pricing_terms", "Pricing and terms",
                "Prices are shown before tax. Business pricing applies to the quantities listed on each product or in an accepted quote. Product prices on the site are in VND. Full terms: /Home/Terms"),
            new("privacy", "Privacy",
                "TDev collects account details, delivery addresses and order/quote history that the customer provides, and uses them to process orders, prepare quotes, give support and send updates the customer opted in to. " +
                "Customers can update their profile, unsubscribe from promotions or ask to delete their account by writing to support@tdev.com. Full policy: /Home/Privacy"),
            new("about", "About TDev",
                "TDev helps people and teams find genuine devices with honest pricing and real support: phones, laptops, audio and accessories (the catalogue also has printers and office furniture). " +
                "Reasons teams choose TDev: genuine products with manufacturer warranty, business-ready (volume pricing, tax invoices, purchase orders, one coordinated delivery) and expert support from a real person. More: /Home/About"),
        };
    }
}
