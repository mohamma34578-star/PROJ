using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;

namespace WatthaqArchiveSystem.Services
{
    public static class WhatsAppService
    {
        // 1. ضع الرقم ومفتاح الـ API الخاص بك هنا
        private static string PhoneNumber = "9647719136778"; // رقمك بدون علامة +
        private static string ApiKey = "ZhQALcgtdmyq"; // الكود الذي وصلك من البوت

        // دالة الإرسال
        public static async Task SendMessageAsync(string messageBody)
        {
            try
            {
                // تحويل النص ليناسب روابط الويب (مثلاً المسافات تصبح %20)
                string encodedMessage = Uri.EscapeDataString(messageBody);

                // رابط الخدمة
                string url = $"https://api.callmebot.com/whatsapp.php?phone={PhoneNumber}&text={encodedMessage}&apikey={ApiKey}";

                using (HttpClient client = new HttpClient())
                {
                    // إرسال الطلب
                    await client.GetAsync(url);
                }
            }
            catch (Exception ex)
            {
                // في حال انقطاع النت، لا نوقف البرنامج، فقط نسجل الخطأ أو نتجاهله
                // MessageBox.Show("فشل إرسال إشعار الواتساب: " + ex.Message);
            }
        }
    }
}