using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Localization;

namespace Food_Delivery_System___BITERUSH.Helpers
{
    // Arabic text for every message the site shows (validation errors, BLL errors, success messages).
    // The code keeps writing the messages in English; when the "lang" cookie is "ar" they are shown in Arabic.
    // Used by:
    //   - MessagesLocalizer      -> the [Required], [StringLength], ... messages (server and browser validation)
    //   - TranslateMessagesFilter -> errors added with ModelState.AddModelError(...)
    //   - Html.Msg(...)           -> TempData["Success"] / TempData["Error"] in _Messages.cshtml
    public static class Messages
    {
        private static IHttpContextAccessor? _httpContextAccessor;

        // Called once in Program.cs
        public static void Init(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private static readonly Dictionary<string, string> Arabic = new Dictionary<string, string>
        {
            // ---------- Forms (DTO validation) ----------
            ["Please enter your full name."] = "من فضلك اكتب اسمك بالكامل.",
            ["Please enter your email."] = "من فضلك اكتب الإيميل.",
            ["Please enter a valid email."] = "من فضلك اكتب إيميل صحيح.",
            ["Please enter your phone."] = "من فضلك اكتب رقم الموبايل.",
            ["Please enter your street."] = "من فضلك اكتب الشارع.",
            ["Please enter your area."] = "من فضلك اكتب المنطقة.",
            ["Please enter a password."] = "من فضلك اكتب كلمة السر.",
            ["Please enter your password."] = "من فضلك اكتب كلمة السر.",
            ["Please confirm your password."] = "من فضلك أكّد كلمة السر.",
            ["Password must be at least 8 characters."] = "كلمة السر لازم تكون 8 حروف على الأقل.",
            ["Passwords don't match."] = "كلمتين السر مش متطابقين.",
            ["You must agree to the terms & privacy policy."] = "لازم توافق على الشروط وسياسة الخصوصية.",
            ["Name can't be longer than 100 characters."] = "الاسم مينفعش يزيد عن 100 حرف.",
            ["Name can't be longer than 50 characters."] = "الاسم مينفعش يزيد عن 50 حرف.",
            ["Email can't be longer than 100 characters."] = "الإيميل مينفعش يزيد عن 100 حرف.",
            ["Phone can't be longer than 20 characters."] = "رقم الموبايل مينفعش يزيد عن 20 رقم.",
            ["Street can't be longer than 150 characters."] = "الشارع مينفعش يزيد عن 150 حرف.",
            ["Area can't be longer than 100 characters."] = "المنطقة مينفعش تزيد عن 100 حرف.",
            ["Can't be longer than 100 characters."] = "مينفعش يزيد عن 100 حرف.",
            ["Notes can't be longer than 300 characters."] = "الملاحظات مينفعش تزيد عن 300 حرف.",
            ["Description can't be longer than 500 characters."] = "الوصف مينفعش يزيد عن 500 حرف.",
            ["Please enter the English name."] = "من فضلك اكتب الاسم بالإنجليزي.",
            ["Please enter the Arabic name."] = "من فضلك اكتب الاسم بالعربي.",
            ["Please choose a category."] = "من فضلك اختار القسم.",
            ["Price must be more than 0."] = "السعر لازم يكون أكبر من 0.",
            ["This field is required."] = "الخانة دي مطلوبة.",
            ["Please enter a valid value."] = "من فضلك اكتب قيمة صحيحة.",
            ["Please enter a number."] = "من فضلك اكتب رقم.",

            // ---------- Account ----------
            ["Wrong email or password."] = "الإيميل أو كلمة السر غلط.",
            ["Too many login attempts. Please wait a minute and try again."] = "محاولات دخول كتير. استنى دقيقة وجرّب تاني.",
            ["This email is already registered."] = "الإيميل ده متسجل قبل كده.",
            ["Your current password is wrong."] = "كلمة السر الحالية غلط.",
            ["Account not found."] = "الحساب مش موجود.",
            ["Your account is not active."] = "حسابك مش مفعّل.",
            ["You can't delete your account while you have orders in progress."] = "مينفعش تمسح حسابك وعندك طلبات لسه ماوصلتش.",
            ["Your account was created. You can log in now."] = "حسابك اتعمل. تقدر تسجل دخول دلوقتي.",
            ["Your changes were saved."] = "التعديلات اتحفظت.",
            ["Your account was deleted."] = "حسابك اتمسح.",

            // ---------- Cart + orders ----------
            ["Your cart is empty."] = "السلة فاضية.",
            ["Your cart couldn't be updated. Please try again."] = "السلة متحدثتش. جرّب تاني.",
            ["Your order couldn't be placed. Please try again."] = "الطلب متسجلش. جرّب تاني.",
            ["Your cart changed while placing the order. Please check it and try again."] = "السلة اتغيّرت وإنت بتأكد الطلب. راجعها وجرّب تاني.",
            ["Use \"Mark delivered & paid\" after the customer pays."] = "استخدم زرار \"تم التوصيل والدفع\" بعد ما العميل يدفع.",
            ["Only an order that is out for delivery can be marked as delivered & paid."] = "مينفعش تعلّم إن الطلب وصل واتدفع غير لما يكون في الطريق.",
            ["This product is not available right now."] = "المنتج ده مش متاح دلوقتي.",
            ["Order not found."] = "الطلب مش موجود.",
            ["Please choose a status."] = "من فضلك اختار الحالة.",
            ["This order is finished, its status can't be changed."] = "الطلب ده خلص، مينفعش تغيّر حالته.",
            ["The order couldn't be updated. Please try again."] = "الطلب متحدثش. جرّب تاني.",
            ["Order status updated."] = "حالة الطلب اتحدثت.",
            ["Order marked as delivered & paid."] = "الطلب اتعلّم إنه وصل واتدفع.",

            // ---------- Products + pictures ----------
            ["Product not found."] = "المنتج مش موجود.",
            ["Product added."] = "المنتج اتضاف.",
            ["Product updated."] = "المنتج اتعدّل.",
            ["Product deleted."] = "المنتج اتمسح.",
            ["The product couldn't be saved. Please try again."] = "المنتج متحفظش. جرّب تاني.",
            ["The product couldn't be deleted. It may be used in an order."] = "المنتج متمسحش. ممكن يكون موجود في طلب.",
            ["This product is in old orders, so it can't be deleted. Turn off \"Available\" instead."] = "المنتج ده موجود في طلبات قديمة، فمينفعش يتمسح. اقفل \"متاح\" بدل كده.",
            ["The picture file is empty."] = "ملف الصورة فاضي.",
            ["The picture must be 2 MB or less."] = "الصورة لازم تكون 2 ميجا أو أقل.",
            ["The picture must be PNG or JPG."] = "الصورة لازم تكون PNG أو JPG.",
            ["The file is not a real PNG or JPG picture."] = "الملف ده مش صورة PNG أو JPG حقيقية.",
            ["The picture type doesn't match its file name."] = "نوع الصورة مش مطابق لاسم الملف.",

            // ---------- Categories + customers ----------
            ["Category not found."] = "القسم مش موجود.",
            ["A category with this name already exists."] = "في قسم بالاسم ده قبل كده.",
            ["This category has products. Move them to another category or delete them first."] = "القسم ده فيه منتجات. انقلها لقسم تاني أو امسحها الأول.",
            ["Category added."] = "القسم اتضاف.",
            ["Category updated."] = "القسم اتعدّل.",
            ["Category deleted."] = "القسم اتمسح.",
            ["Customer account deleted."] = "حساب العميل اتمسح."
        };

        // Order status names inside the "An order can't go from X to Y." message
        private static readonly Dictionary<string, string> StatusArabic = new Dictionary<string, string>
        {
            ["Pending"] = "قيد الانتظار",
            ["Preparing"] = "جاري التحضير",
            ["OutForDelivery"] = "في الطريق",
            ["Delivered"] = "تم التوصيل",
            ["Cancelled"] = "ملغي"
        };

        // English message -> Arabic (a message we don't know stays in English)
        public static string ToArabic(string english)
        {
            if (Arabic.TryGetValue(english, out string? arabic))
                return arabic;

            // Messages that have a name or a status inside them
            var notAvailable = Regex.Match(english, "^\"(.+)\" is not available now\\. Please remove it from your cart\\.$");
            if (notAvailable.Success)
                return $"\"{notAvailable.Groups[1].Value}\" مش متاح دلوقتي. شيله من السلة لو سمحت.";

            var changed = Regex.Match(english, "^The price or availability of \"(.+)\" just changed\\. Please check your cart and try again\\.$");
            if (changed.Success)
                return $"سعر \"{changed.Groups[1].Value}\" أو حالة توفره اتغيّرت دلوقتي. راجع السلة وجرّب تاني.";

            var badStatus = Regex.Match(english, "^An order can't go from (\\w+) to (\\w+)\\.$");
            if (badStatus.Success)
                return $"الطلب مينفعش يتنقل من \"{StatusArabic.GetValueOrDefault(badStatus.Groups[1].Value, badStatus.Groups[1].Value)}\" لـ \"{StatusArabic.GetValueOrDefault(badStatus.Groups[2].Value, badStatus.Groups[2].Value)}\".";

            return english;
        }

        public static bool IsArabic(HttpContext? httpContext)
        {
            return httpContext?.Request.Cookies[Lang.CookieName] == "ar";
        }

        // The message in the language of the current request
        public static string ForCurrentRequest(string english)
        {
            return IsArabic(_httpContextAccessor?.HttpContext) ? ToArabic(english) : english;
        }
    }

    // Gives the [Required], [StringLength], [Compare], ... messages in the current language
    // (registered with AddDataAnnotationsLocalization in Program.cs)
    public class MessagesLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] =>
            new LocalizedString(name, Messages.ForCurrentRequest(name));

        public LocalizedString this[string name, params object[] arguments] =>
            new LocalizedString(name, string.Format(Messages.ForCurrentRequest(name), arguments));

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) =>
            Enumerable.Empty<LocalizedString>();
    }

    // Before a page is shown: the errors added with ModelState.AddModelError(...) are translated too
    public class TranslateMessagesFilter : IResultFilter
    {
        public void OnResultExecuting(ResultExecutingContext context)
        {
            if (!Messages.IsArabic(context.HttpContext))
                return;

            foreach (ModelStateEntry entry in context.ModelState.Values)
            {
                var errors = entry.Errors.ToList();
                entry.Errors.Clear();

                foreach (var error in errors)
                {
                    if (string.IsNullOrEmpty(error.ErrorMessage))
                        entry.Errors.Add(error);                                   // no text (an exception) -> keep it
                    else
                        entry.Errors.Add(Messages.ToArabic(error.ErrorMessage));
                }
            }
        }

        public void OnResultExecuted(ResultExecutedContext context)
        {
        }
    }
}
