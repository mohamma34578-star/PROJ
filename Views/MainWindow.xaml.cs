using System;
using System.Collections.ObjectModel;
using System.Data.SQLite;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using WatthaqArchiveSystem.Models;
using WatthaqArchiveSystem.Services;
using System.IO;
using System.Diagnostics;
using System.Windows.Controls;

namespace WatthaqArchiveSystem.Views
{
    public partial class MainWindow : Window
    {
        private ObservableCollection<Document> documents;
        private ObservableCollection<Category> categories;

        private void ApplyFilters()
        {
            string searchText = SearchTextBox.Text;
            if (searchText == "ابحث عن وثيقة...") searchText = "";

            var filteredDocs = documents.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                filteredDocs = filteredDocs.Where(d =>
                    d.Title.Contains(searchText) ||
                    (d.Description != null && d.Description.Contains(searchText)));
            }

            if (CategoryFilterComboBox.SelectedValue != null)
            {
                int categoryId = (int)CategoryFilterComboBox.SelectedValue;
                filteredDocs = filteredDocs.Where(d => d.CategoryId == categoryId);
            }

            if (DateFilterPicker.SelectedDate != null)
            {
                DateTime selectedDate = DateFilterPicker.SelectedDate.Value;
                filteredDocs = filteredDocs.Where(d => d.CreatedDate.Date == selectedDate.Date);
            }

            DocumentsDataGrid.ItemsSource = new ObservableCollection<Document>(filteredDocs);
            UpdateEmptyStateAndActions();
        }

        private void UpdateEmptyStateAndActions()
        {
            bool hasSelected = DocumentsDataGrid.SelectedItem is Document;
            EditDocumentActionButton.IsEnabled = hasSelected;
            DeleteDocumentButton.IsEnabled = hasSelected;
            PrintDocumentButton.IsEnabled = hasSelected;

            bool hasRows = DocumentsDataGrid.Items.Count > 0;
            EmptyStateText.Visibility = hasRows ? Visibility.Collapsed : Visibility.Visible;
        }

        public MainWindow()
        {
            InitializeComponent();
            LoadUserInfo();
            LoadCategories();
            LoadDocuments();
        }

        private void LoadUserInfo()
        {
            if (AuthService.CurrentUser != null)
            {
                UserNameText.Text = AuthService.CurrentUser.FullName;
            }
        }

        private void DocumentsDataGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            // التأكد من أن المستخدم ضغط على سطر يحتوي بيانات وليس مساحة فارغة
            if (DocumentsDataGrid.SelectedItem is Document selectedDoc)
            {
                // التحقق من أن مسار الملف غير فارغ
                if (string.IsNullOrWhiteSpace(selectedDoc.FilePath))
                {
                    MessageBox.Show("لا يوجد مسار ملف محفوظ لهذه الوثيقة.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // التحقق من وجود الملف فعلياً على القرص
                if (!File.Exists(selectedDoc.FilePath))
                {
                    MessageBox.Show($"الملف غير موجود في المسار:\n{selectedDoc.FilePath}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                try
                {
                    // فتح الملف باستخدام البرنامج الافتراضي للنظام
                    new Process
                    {
                        StartInfo = new ProcessStartInfo(selectedDoc.FilePath)
                        {
                            UseShellExecute = true // ضروري جداً لفتح الملف حسب نوعه (pdf, docx, jpg...)
                        }
                    }.Start();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"حدث خطأ أثناء محاولة فتح الملف:\n{ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void LoadCategories()
        {
            categories = new ObservableCollection<Category>();

            using (var connection = DatabaseService.GetConnection())
            {
                connection.Open();
                string query = "SELECT Id, Name, Description, Color FROM Categories WHERE IsActive = 1";

                using (var command = new SQLiteCommand(query, connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        categories.Add(new Category
                        {
                            Id = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            Description = reader.IsDBNull(2) ? "" : reader.GetString(2),
                            Color = reader.IsDBNull(3) ? "#3498DB" : reader.GetString(3)
                        });
                    }
                }
            }

            CategoryFilterComboBox.ItemsSource = categories;
            CategoryFilterComboBox.DisplayMemberPath = "Name";
            CategoryFilterComboBox.SelectedValuePath = "Id";
        }

        private void LoadDocuments()
        {
            documents = new ObservableCollection<Document>();

            using (var connection = DatabaseService.GetConnection())
            {
                connection.Open();
                string query = @"
                    SELECT d.Id, d.Title, d.Description, d.CategoryId, c.Name as CategoryName,
                           d.FilePath, d.FileType, d.FileSize, d.CreatedDate, d.ModifiedDate,
                           d.CreatedBy, u.FullName as CreatedByName, d.Tags
                    FROM Documents d
                    LEFT JOIN Categories c ON d.CategoryId = c.Id
                    LEFT JOIN Users u ON d.CreatedBy = u.Id
                    ORDER BY d.CreatedDate ASC";

                using (var command = new SQLiteCommand(query, connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        documents.Add(new Document
                        {
                            Id = reader.GetInt32(0),
                            Title = reader.GetString(1),
                            Description = reader.IsDBNull(2) ? "" : reader.GetString(2),
                            CategoryId = reader.GetInt32(3),
                            CategoryName = reader.IsDBNull(4) ? "" : reader.GetString(4),
                            FilePath = reader.GetString(5),
                            FileType = reader.IsDBNull(6) ? "" : reader.GetString(6),
                            FileSize = reader.IsDBNull(7) ? 0 : reader.GetInt64(7),
                            CreatedDate = DateTime.Parse(reader.GetString(8)),
                            ModifiedDate = reader.IsDBNull(9) ? (DateTime?)null : DateTime.Parse(reader.GetString(9)),
                            CreatedBy = reader.GetInt32(10),
                            CreatedByName = reader.IsDBNull(11) ? "" : reader.GetString(11),
                            Tags = reader.IsDBNull(12) ? "" : reader.GetString(12)
                        });
                    }
                }
            }

            int sequence = 1;
            foreach (var doc in documents)
            {
                doc.SequenceNumber = sequence++;
            }

            DocumentsDataGrid.ItemsSource = documents;
            UpdateEmptyStateAndActions();
        }

        // معالجات أزرار النافذة
        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                this.DragMove();
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        // معالجات القائمة الجانبية
        private void UsersManagement_Click(object sender, RoutedEventArgs e)
        {
            var w = new ChangePasswordWindow();
            w.Owner = this;
            w.ShowDialog();
        }

        private void Backup_Click(object sender, RoutedEventArgs e)
        {
            // التحقق من صلاحية المستخدم (اختياري - يفضل أن يكون للمدير فقط)
            if (AuthService.CurrentUser.Role != "Admin")
            {
                MessageBox.Show("عذراً، هذه الميزة متاحة للمدير العام فقط.", "صلاحيات غير كافية", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var backupWindow = new BackupWindow();
            backupWindow.Owner = this;
            backupWindow.ShowDialog();
        }

        private void AIArchive_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("سيتم فتح واجهة الأرشفة بالذكاء الاصطناعي قريباً", "قيد التطوير",
                          MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Reports_Click(object sender, RoutedEventArgs e)
        {
            var reportsWindow = new ReportsWindow();
            reportsWindow.Owner = this;
            reportsWindow.ShowDialog();
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("هل أنت متأكد من تسجيل الخروج؟", "تسجيل الخروج",
                                       MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                AuthService.Logout();
                LoginWindow loginWindow = new LoginWindow();
                loginWindow.Show();
                this.Close();
            }
        }

        // معالجات البحث
        private void SearchTextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (SearchTextBox.Text == "ابحث عن وثيقة...")
            {
                SearchTextBox.Text = "";
                SearchTextBox.Foreground = (System.Windows.Media.Brush)FindResource("TextPrimaryColor");
            }
        }

        private void SearchTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(SearchTextBox.Text))
            {
                SearchTextBox.Text = "ابحث عن وثيقة...";
                SearchTextBox.Foreground = (System.Windows.Media.Brush)FindResource("TextSecondaryColor");
            }
        }

        private void Search_Click(object sender, RoutedEventArgs e)
        {
            ApplyFilters();
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!IsLoaded) return;
            ApplyFilters();
        }

        // معالجات العمليات على الوثائق
        private void AddDocument_Click(object sender, RoutedEventArgs e)
        {
            var editorWindow = new DocumentEditorWindow();
            editorWindow.Owner = this;

            // إذا تم الحفظ بنجاح (DialogResult == true)، نعيد تحميل القائمة
            if (editorWindow.ShowDialog() == true)
            {
                LoadDocuments(); // هذه الدالة موجودة بالفعل في كودك
            }
        }

        private void DeleteDocument_Click(object sender, RoutedEventArgs e)
        {
            if (DocumentsDataGrid.SelectedItem is Document selectedDoc)
            {
                var result = MessageBox.Show($"هل أنت متأكد من حذف الوثيقة: {selectedDoc.Title}؟",
                                             "تأكيد الحذف",
                                             MessageBoxButton.YesNo,
                                             MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        using (var connection = DatabaseService.GetConnection())
                        {
                            connection.Open();
                            string query = "DELETE FROM Documents WHERE Id = @Id";
                            using (var command = new SQLiteCommand(query, connection))
                            {
                                command.Parameters.AddWithValue("@Id", selectedDoc.Id);
                                command.ExecuteNonQuery();
                            }
                        }

                        // تحديث القائمة بعد الحذف
                        LoadDocuments();
                        MessageBox.Show("تم الحذف بنجاح", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"فشل الحذف: {ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("الرجاء اختيار وثيقة للحذف", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void PrintDocument_Click(object sender, RoutedEventArgs e)
        {
            if (DocumentsDataGrid.SelectedItem is Document selectedDoc)
            {
                if (string.IsNullOrWhiteSpace(selectedDoc.FilePath) || !File.Exists(selectedDoc.FilePath))
                {
                    MessageBox.Show("ملف الوثيقة غير موجود أو تم حذفه.", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                try
                {
                    // استخدام عملية النظام لطباعة الملف مباشرة
                    Process process = new Process();
                    process.StartInfo.FileName = selectedDoc.FilePath;
                    process.StartInfo.UseShellExecute = true;
                    process.StartInfo.Verb = "print"; // الأمر السحري للطباعة المباشرة
                    process.Start();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"لا يوجد برنامج مثبت يدعم طباعة هذا النوع من الملفات.\nالخطأ: {ex.Message}",
                                    "خطأ في الطباعة", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            else
            {
                MessageBox.Show("الرجاء اختيار وثيقة للطباعة", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ManageCategories_Click(object sender, RoutedEventArgs e)
        {
            var categoryWindow = new CategoryManagementWindow();
            categoryWindow.Owner = this;
            categoryWindow.ShowDialog();

            // إعادة تحميل الفئات في النافذة الرئيسية لتظهر التعديلات الجديدة
            LoadCategories();
            LoadDocuments(); // لتحديث ألوان الفئات في الجدول إذا تغي
        }

        private void CategoryFilterComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (!IsLoaded) return;
            ApplyFilters();
        }

        private void DateFilterPicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded) return;
            ApplyFilters();
        }

        private void DocumentsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateEmptyStateAndActions();
        }

        private void EditDocument_Click(object sender, RoutedEventArgs e)
        {
            // التأكد من اختيار عنصر من الجدول
            if (DocumentsDataGrid.SelectedItem is Document selectedDoc)
            {
                // إنشاء النافذة وتمرير الوثيقة المختارة
                var editorWindow = new DocumentEditorWindow(selectedDoc);
                editorWindow.Owner = this; // جعل النافذة الرئيسية هي المالك

                // عرض النافذة وانتظار إغلاقها
                if (editorWindow.ShowDialog() == true)
                {
                    LoadDocuments(); // تحديث الجدول بعد التعديل
                }
            }
            else
            {
                MessageBox.Show("الرجاء اختيار وثيقة للتعديل", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ScanDocument_Click(object sender, RoutedEventArgs e)
        {
            // إنشاء نسخة من نافذة المسح الضوئي الجديدة
            WatthaqArchiveSystem.Views.ScanWindow scanWin = new WatthaqArchiveSystem.Views.ScanWindow();

            // عرض النافذة وتجميد النافذة الخلفية حتى يتم إغلاق هذه
            scanWin.ShowDialog();

            // بعد الإغلاق، قم بتحديث الجدول لرؤية الملف الجديد
            LoadDocuments();
        }
    }
}
