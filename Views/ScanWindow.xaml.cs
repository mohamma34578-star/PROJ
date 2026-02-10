using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging; // لعرض الصور
using System.IO;
using WIA; // تأكد من إضافة المكتبة
using System.Collections.Generic;
using System.Data.SQLite;
using WatthaqArchiveSystem.Models;
using WatthaqArchiveSystem.Services;

namespace WatthaqArchiveSystem.Views
{
    public partial class ScanWindow : Window
    {
        string finalFilePath = ""; // لحفظ مسار الملف النهائي
        private List<Category> categories = new List<Category>();

        public ScanWindow()
        {
            InitializeComponent();
            LoadCategories();
        }

        // تحريك النافذة عند الضغط على العنوان
        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                this.DragMove();
        }

        // زر الإغلاق
        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        // ==========================================
        // زر بدء المسح الضوئي
        // ==========================================
        private void btnStartScan_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                CommonDialog dialog = new CommonDialog();
                ImageFile scannedImage = dialog.ShowAcquireImage(
                    WiaDeviceType.ScannerDeviceType,
                    WiaImageIntent.ColorIntent,
                    WiaImageBias.MaximizeQuality,
                    "{B96B3CAE-0728-11D3-9D7B-0000F81EF32E}", // JPEG
                    false, true, false
                );

                if (scannedImage != null)
                {
                    // 1. تحديد مسار الحفظ (مجلد Attachments)
                    string appPath = AppDomain.CurrentDomain.BaseDirectory;
                    string attachmentsDir = Path.Combine(appPath, "Attachments");

                    if (!Directory.Exists(attachmentsDir))
                        Directory.CreateDirectory(attachmentsDir);

                    // 2. إنشاء اسم فريد
                    string fileName = "Scan_" + Guid.NewGuid().ToString() + ".jpg";
                    finalFilePath = Path.Combine(attachmentsDir, fileName);

                    // 3. حفظ الملف في المجلد
                    // ملاحظة: إذا كان الملف موجوداً سابقاً يجب حذفه (في حالة الإعادة)
                    if (File.Exists(finalFilePath)) File.Delete(finalFilePath);

                    scannedImage.SaveFile(finalFilePath);

                    // 4. عرض الصورة في الـ Image Control
                    // نستخدم دالة خاصة لكي لا يقفل النظام الملف (يمنع المشاكل)
                    DisplayImage(finalFilePath);

                    // تحديث الواجهة
                    txtFileName.Text = fileName;
                    if (string.IsNullOrEmpty(txtTitle.Text)) txtTitle.Text = "وثيقة ممسوحة " + DateTime.Now.ToShortDateString();
                }
            }
            catch (System.Runtime.InteropServices.COMException ex)
            {
                if ((uint)ex.ErrorCode != 0x80210015) // تجاهل الإلغاء
                    MessageBox.Show("خطأ في الماسح: " + ex.Message);
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ: " + ex.Message);
            }
        }

        // دالة مساعدة لعرض الصورة بدون قفل الملف
        private void DisplayImage(string path)
        {
            try
            {
                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad; // حمل الصورة للذاكرة واترك الملف
                bitmap.UriSource = new Uri(path);
                bitmap.EndInit();
                imgPreview.Source = bitmap;
            }
            catch
            {
                MessageBox.Show("لا يمكن عرض المعاينة.");
            }
        }

        // ==========================================
        // زر الحفظ لقاعدة البيانات
        // ==========================================
        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(finalFilePath) || !File.Exists(finalFilePath))
            {
                MessageBox.Show("يرجى إجراء المسح الضوئي أولاً.");
                return;
            }

            if (string.IsNullOrEmpty(txtTitle.Text))
            {
                MessageBox.Show("يرجى كتابة عنوان للوثيقة.");
                return;
            }

            if (CategoryComboBox.SelectedValue == null)
            {
                MessageBox.Show("يرجى اختيار فئة للوثيقة.");
                return;
            }

            if (AuthService.CurrentUser == null)
            {
                MessageBox.Show("الجلسة منتهية، يرجى تسجيل الدخول مجدداً.");
                return;
            }

            try
            {
                // استدعاء الاتصال من الكلاس الجاهز
                using (var con = DatabaseService.GetConnection())
                {
                    con.Open();
                    string insertQuery = @"
                        INSERT INTO Documents 
                        (Title, Description, CategoryId, FilePath, FileType, FileSize, CreatedDate, CreatedBy) 
                        VALUES (@Title, @Desc, @CatId, @Path, @Type, @Size, @Date, @User)";

                    using (var cmd = new SQLiteCommand(insertQuery, con))
                    {
                        FileInfo fileInfo = new FileInfo(finalFilePath);

                        cmd.Parameters.AddWithValue("@Title", txtTitle.Text);
                        cmd.Parameters.AddWithValue("@Desc", "");
                        cmd.Parameters.AddWithValue("@CatId", CategoryComboBox.SelectedValue);
                        cmd.Parameters.AddWithValue("@Path", finalFilePath);
                        cmd.Parameters.AddWithValue("@Type", fileInfo.Extension);
                        cmd.Parameters.AddWithValue("@Size", fileInfo.Length);
                        cmd.Parameters.AddWithValue("@Date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        cmd.Parameters.AddWithValue("@User", AuthService.CurrentUser.Id);

                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("تم الحفظ بنجاح!");
                this.Close(); // إغلاق النافذة بعد الحفظ
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطأ في الحفظ: " + ex.Message);
            }
        }

        private void txtTitle_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {

        }

        private void LoadCategories()
        {
            try
            {
                categories.Clear();

                using (var connection = DatabaseService.GetConnection())
                {
                    connection.Open();
                    string query = "SELECT Id, Name FROM Categories WHERE IsActive = 1";
                    using (var command = new SQLiteCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            categories.Add(new Category
                            {
                                Id = reader.GetInt32(0),
                                Name = reader.GetString(1)
                            });
                        }
                    }
                }

                CategoryComboBox.ItemsSource = categories;
                if (categories.Count > 0)
                {
                    CategoryComboBox.SelectedIndex = 0;
                }
                else
                {
                    MessageBox.Show("لا توجد فئات مفعّلة، يرجى إضافة فئة أولاً.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطأ في تحميل الفئات: " + ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
    