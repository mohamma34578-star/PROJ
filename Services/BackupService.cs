using System;
using System.IO;

namespace WatthaqArchiveSystem.Services
{
    public class BackupService
    {
        // مسار قاعدة البيانات الحالية
        private static string _dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "WatthaqDB.db");

        public static void CreateBackup(string destinationPath)
        {
            try
            {
                // التأكد من أن قاعدة البيانات موجودة
                if (!File.Exists(_dbPath))
                    throw new FileNotFoundException("ملف قاعدة البيانات غير موجود.");

                // نسخ الملف إلى المسار الجديد
                File.Copy(_dbPath, destinationPath, true);
            }
            catch (Exception ex)
            {
                throw new Exception($"فشل إنشاء النسخة الاحتياطية: {ex.Message}");
            }
        }

        public static void RestoreBackup(string sourcePath)
        {
            try
            {
                // التحقق من أن الملف المختار هو ملف قاعدة بيانات صالح (تحقق بسيط)
                if (!File.Exists(sourcePath))
                    throw new FileNotFoundException("ملف النسخة الاحتياطية غير موجود.");

                // خطوة أمان: أخذ نسخة مؤقتة من البيانات الحالية قبل الاستبدال
                string tempBackup = _dbPath + ".bak";
                File.Copy(_dbPath, tempBackup, true);

                try
                {
                    // محاولة استبدال قاعدة البيانات
                    // ملاحظة: يجب التأكد من عدم وجود عمليات كتابة نشطة
                    File.Copy(sourcePath, _dbPath, true);

                    // إذا نجح الاستبدال، نحذف النسخة المؤقتة
                    if (File.Exists(tempBackup)) File.Delete(tempBackup);
                }
                catch
                {
                    // في حال الفشل، نستعيد النسخة المؤقتة
                    if (File.Exists(tempBackup))
                    {
                        File.Copy(tempBackup, _dbPath, true);
                    }
                    throw;
                }
            }
            catch (Exception ex)
            {
                // إذا كان الملف مستخدماً من قبل النظام (Database Locked)
                if (ex.Message.Contains("used by another process"))
                {
                    throw new Exception("لا يمكن استعادة البيانات والبرنامج قيد التشغيل الكامل.\nيرجى إعادة تشغيل البرنامج والمحاولة فوراً قبل فتح أي وثائق.");
                }
                throw new Exception($"فشل استعادة النسخة الاحتياطية: {ex.Message}");
            }
        }
    }
}