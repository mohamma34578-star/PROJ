using Microsoft.Win32;
using System;
using System.Windows;
using WatthaqArchiveSystem.Services;

namespace WatthaqArchiveSystem.Views
{
    public partial class BackupWindow : Window
    {
        public BackupWindow()
        {
            InitializeComponent();
        }

        private void CreateBackupBtn_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "Watthaq Database Backup (*.db)|*.db",
                FileName = $"Watthaq_Backup_{DateTime.Now:yyyyMMdd_HHmm}.db",
                Title = "اختر مكان حفظ النسخة الاحتياطية"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    BackupService.CreateBackup(saveFileDialog.FileName);
                    MessageBox.Show("تم إنشاء النسخة الاحتياطية بنجاح ✅", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"حدث خطأ: {ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void RestoreBackupBtn_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("هل أنت متأكد تماماً؟\nسيتم حذف جميع البيانات الحالية واستبدالها بالنسخة المختارة.\nلا يمكن التراجع عن هذه العملية.",
                                         "تحذير هام",
                                         MessageBoxButton.YesNo,
                                         MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                OpenFileDialog openFileDialog = new OpenFileDialog
                {
                    Filter = "Watthaq Database Backup (*.db)|*.db",
                    Title = "اختر ملف النسخة الاحتياطية للاستعادة"
                };

                if (openFileDialog.ShowDialog() == true)
                {
                    try
                    {
                        BackupService.RestoreBackup(openFileDialog.FileName);

                        MessageBox.Show("تمت استعادة البيانات بنجاح.\nسيتم إعادة تشغيل التطبيق الآن لتطبيق التغييرات.",
                                      "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);

                        // إعادة تشغيل التطبيق لضمان تحميل البيانات الجديدة بشكل صحيح
                        System.Diagnostics.Process.Start(Application.ResourceAssembly.Location);
                        Application.Current.Shutdown();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"حدث خطأ أثناء الاستعادة: {ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }
    }
}