using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.Data.SQLite;
using System.IO;
using System.Text;
using System.Windows;
using WatthaqArchiveSystem.Models;
using WatthaqArchiveSystem.Services;

namespace WatthaqArchiveSystem.Views
{
    // كلاس مساعد لعرض البيانات في التقرير
    public class ReportItem : Document
    {
        public string FileSizeKB => (FileSize / 1024.0).ToString("N2");
    }

    public partial class ReportsWindow : Window
    {
        private ObservableCollection<ReportItem> _reportData;

        public ReportsWindow()
        {
            InitializeComponent();
            LoadInitialData();
            LoadUsers();
            CalculateStats();
        }

        private void LoadInitialData()
        {
            // تعيين تواريخ افتراضية (من بداية الشهر الحالي)
            StartDatePicker.SelectedDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            EndDatePicker.SelectedDate = DateTime.Now;
        }

        private void LoadUsers()
        {
            using (var connection = DatabaseService.GetConnection())
            {
                connection.Open();
                var users = new ObservableCollection<User>();
                // إضافة خيار "الكل"
                users.Add(new User { Id = 0, FullName = "--- كل المستخدمين ---" });

                string query = "SELECT Id, FullName FROM Users";
                using (var cmd = new SQLiteCommand(query, connection))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        users.Add(new User
                        {
                            Id = reader.GetInt32(0),
                            FullName = reader.GetString(1)
                        });
                    }
                }
                UserFilterCombo.ItemsSource = users;
                UserFilterCombo.SelectedIndex = 0;
            }
        }

        private void CalculateStats()
        {
            try
            {
                using (var connection = DatabaseService.GetConnection())
                {
                    connection.Open();

                    // 1. إجمالي العدد
                    var cmdCount = new SQLiteCommand("SELECT COUNT(*) FROM Documents", connection);
                    long count = (long)cmdCount.ExecuteScalar();
                    TotalDocsText.Text = count.ToString();

                    // 2. إجمالي الحجم
                    var cmdSize = new SQLiteCommand("SELECT IFNULL(SUM(FileSize), 0) FROM Documents", connection);
                    long sizeBytes = (long)cmdSize.ExecuteScalar();
                    double sizeMB = sizeBytes / (1024.0 * 1024.0);
                    TotalSizeText.Text = $"{sizeMB:N2} MB";

                    // 3. وثائق هذا الشهر
                    var firstDay = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1).ToString("yyyy-MM-dd");
                    var cmdMonth = new SQLiteCommand($"SELECT COUNT(*) FROM Documents WHERE CreatedDate >= '{firstDay}'", connection);
                    long monthCount = (long)cmdMonth.ExecuteScalar();
                    MonthDocsText.Text = monthCount.ToString();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطأ في حساب الإحصائيات: " + ex.Message);
            }
        }

        private void GenerateReport_Click(object sender, RoutedEventArgs e)
        {
            _reportData = new ObservableCollection<ReportItem>();

            try
            {
                using (var connection = DatabaseService.GetConnection())
                {
                    connection.Open();

                    // بناء الاستعلام ديناميكياً
                    string query = @"
                        SELECT d.Title, c.Name as CategoryName, u.FullName as CreatedByName, 
                               d.CreatedDate, d.FileSize
                        FROM Documents d
                        LEFT JOIN Categories c ON d.CategoryId = c.Id
                        LEFT JOIN Users u ON d.CreatedBy = u.Id
                        WHERE 1=1 ";

                    if (StartDatePicker.SelectedDate.HasValue)
                        query += $" AND d.CreatedDate >= '{StartDatePicker.SelectedDate.Value:yyyy-MM-dd 00:00:00}'";

                    if (EndDatePicker.SelectedDate.HasValue)
                        query += $" AND d.CreatedDate <= '{EndDatePicker.SelectedDate.Value:yyyy-MM-dd 23:59:59}'";

                    if (UserFilterCombo.SelectedValue != null && (int)UserFilterCombo.SelectedValue != 0)
                        query += $" AND d.CreatedBy = {(int)UserFilterCombo.SelectedValue}";

                    query += " ORDER BY d.CreatedDate DESC";

                    using (var cmd = new SQLiteCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            _reportData.Add(new ReportItem
                            {
                                Title = reader.GetString(0),
                                CategoryName = reader.IsDBNull(1) ? "غير مصنف" : reader.GetString(1),
                                CreatedByName = reader.IsDBNull(2) ? "غير معروف" : reader.GetString(2),
                                CreatedDate = DateTime.Parse(reader.GetString(3)),
                                FileSize = reader.GetInt64(4)
                            });
                        }
                    }
                }

                ReportDataGrid.ItemsSource = _reportData;

                if (_reportData.Count == 0)
                    MessageBox.Show("لا توجد بيانات تطابق الفلاتر المحددة.", "نتائج التقرير", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطأ في جلب التقرير: " + ex.Message);
            }
        }

        private void ExportCsv_Click(object sender, RoutedEventArgs e)
        {
            if (_reportData == null || _reportData.Count == 0)
            {
                MessageBox.Show("لا توجد بيانات للتصدير. قم بإنشاء التقرير أولاً.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "CSV Files (*.csv)|*.csv",
                FileName = $"تقرير_أرشيف_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    var sb = new StringBuilder();
                    // العناوين
                    sb.AppendLine("العنوان,الفئة,المستخدم,تاريخ الإضافة,الحجم (KB)");

                    // البيانات
                    foreach (var item in _reportData)
                    {
                        // استبدال الفواصل في النصوص لتجنب مشاكل CSV
                        string title = item.Title.Replace(",", " ");
                        string cat = item.CategoryName.Replace(",", " ");
                        string user = item.CreatedByName.Replace(",", " ");

                        sb.AppendLine($"{title},{cat},{user},{item.CreatedDate},{item.FileSizeKB}");
                    }

                    File.WriteAllText(saveFileDialog.FileName, sb.ToString(), Encoding.UTF8);
                    MessageBox.Show("تم تصدير التقرير بنجاح", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("حدث خطأ أثناء التصدير: " + ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}