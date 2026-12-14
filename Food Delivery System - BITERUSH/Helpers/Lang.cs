using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Food_Delivery_System___BITERUSH.Helpers
{
    // English / Arabic switch.
    // The chosen language is saved in a cookie called "lang" ("en" or "ar").
    // In the views:  @Html.T("Menu", "المنيو")   -> the text in the current language
    public static class Lang
    {
        public const string CookieName = "lang";

        private static readonly CultureInfo English = new CultureInfo("en-US");
        private static readonly CultureInfo Arabic = new CultureInfo("ar-EG");

        public static bool IsArabic(this IHtmlHelper html)
        {
            return html.ViewContext.HttpContext.Request.Cookies[CookieName] == "ar";
        }

        // English or Arabic text
        public static string T(this IHtmlHelper html, string en, string ar)
        {
            return html.IsArabic() ? ar : en;
        }

        // Product / category names are saved in both languages in the database
        public static string Name(this IHtmlHelper html, string en, string? ar)
        {
            return html.IsArabic() && !string.IsNullOrWhiteSpace(ar) ? ar : en;
        }

        // 249 -> "249 EGP" / "249 ج.م"
        public static string Money(this IHtmlHelper html, decimal value)
        {
            return value.ToString("0.##", English) + (html.IsArabic() ? " ج.م" : " EGP");
        }

        // Dates with English or Arabic month names, e.g. "11 Dec 2026 · 07:45 PM" / "11 ديسمبر 2026 · 07:45 م"
        public static string Date(this IHtmlHelper html, DateTime date, string format = "dd MMM yyyy · hh:mm tt")
        {
            return date.ToString(format, html.IsArabic() ? Arabic : English);
        }

        // Order status -> text on the screen
        public static string Status(this IHtmlHelper html, string status)
        {
            return status switch
            {
                "Pending" => html.T("Pending", "قيد الانتظار"),
                "Preparing" => html.T("Preparing", "جاري التحضير"),
                "OutForDelivery" => html.T("Out for delivery", "في الطريق"),
                "Delivered" => html.T("Delivered", "تم التوصيل"),
                "Cancelled" => html.T("Cancelled", "ملغي"),
                _ => status
            };
        }

        // A message (TempData, BLL error) in the current language - see Messages.cs
        public static string Msg(this IHtmlHelper html, object? message)
        {
            string text = message?.ToString() ?? "";
            return html.IsArabic() ? Messages.ToArabic(text) : text;
        }

        // Payment status -> text on the screen
        public static string Payment(this IHtmlHelper html, string paymentStatus)
        {
            return paymentStatus switch
            {
                "Paid" => html.T("Paid", "مدفوع"),
                "Unpaid" => html.T("Unpaid", "غير مدفوع"),
                _ => paymentStatus
            };
        }
    }
}
