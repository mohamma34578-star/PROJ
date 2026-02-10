// الملف: Views/DocumentEditorWindow.xaml.cs
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Windows;
using WatthaqArchiveSystem.Models;
using WatthaqArchiveSystem.Services;

namespace WatthaqArchiveSystem.Views
{
    public partial class DocumentEditorWindow : Window
    {
        private Document _document;
        private bool _isEditMode;

        // في حالة الإضافة الجديدة
        public DocumentEditorWindow()
        {
            InitializeComponent();
            LoadCategories();
            _isEditMode = false;
            _document = new Document();
            Title = "إضافة وثيقة جديدة";
        }

        // في حالة التعديل
        public DocumentEditorWindow(Document doc)
        {
            InitializeComponent();
            LoadCategories();
            _isEditMode = true;
            _document = doc;
            Title = "تعديل الوثيقة";

            // تعبئة البيانات
            TitleTextBox.Text = doc.Title;
            DescriptionTextBox.Text = doc.Description;
            CategoryComboBox.SelectedValue = doc.CategoryId;
            FilePathTextBox.Text = doc.FilePath;
        }

        private void LoadCategories()
        {
            var categories = new List<Category>();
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
        }

        private void SelectFile_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            if (openFileDialog.ShowDialog() == true)
            {
                FilePathTextBox.Text = openFileDialog.FileName;

                // تحديث معلومات الملف
                FileInfo fileInfo = new FileInfo(openFileDialog.FileName);
                _document.FilePath = openFileDialog.FileName;
                _document.FileSize = fileInfo.Length;
                _document.FileType = fileInfo.Extension;
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TitleTextBox.Text) || CategoryComboBox.SelectedValue == null || string.IsNullOrWhiteSpace(FilePathTextBox.Text))
            {
                MessageBox.Show("الرجاء ملء الحقول الإلزامية (العنوان، الفئة، الملف)", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var connection = DatabaseService.GetConnection())
                {
                    connection.Open();
                    string query;

                    if (_isEditMode)
                    {
                        query = @"UPDATE Documents 
                                  SET Title=@Title, Description=@Desc, CategoryId=@CatId, 
                                      FilePath=@Path, FileType=@Type, FileSize=@Size, ModifiedDate=@Date 
                                  WHERE Id=@Id";
                    }
                    else
                    {
                        query = @"INSERT INTO Documents 
                                  (Title, Description, CategoryId, FilePath, FileType, FileSize, CreatedDate, CreatedBy) 
                                  VALUES (@Title, @Desc, @CatId, @Path, @Type, @Size, @Date, @User)";
                    }

                    using (var command = new SQLiteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Title", TitleTextBox.Text);
                        command.Parameters.AddWithValue("@Desc", DescriptionTextBox.Text);
                        command.Parameters.AddWithValue("@CatId", CategoryComboBox.SelectedValue);
                        command.Parameters.AddWithValue("@Path", FilePathTextBox.Text);

                        // إذا لم يتم تغيير الملف في التعديل، نحتفظ بالقيم القديمة أو نعيد حسابها
                        if (File.Exists(FilePathTextBox.Text))
                        {
                            FileInfo info = new FileInfo(FilePathTextBox.Text);
                            command.Parameters.AddWithValue("@Type", info.Extension);
                            command.Parameters.AddWithValue("@Size", info.Length);
                        }
                        else
                        {
                            command.Parameters.AddWithValue("@Type", _document.FileType ?? "");
                            command.Parameters.AddWithValue("@Size", _document.FileSize);
                        }

                        command.Parameters.AddWithValue("@Date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

                        if (_isEditMode)
                        {
                            command.Parameters.AddWithValue("@Id", _document.Id);
                        }
                        else
                        {
                            command.Parameters.AddWithValue("@User", AuthService.CurrentUser.Id);
                        }

                        command.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("تم الحفظ بنجاح", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
                this.DialogResult = true; // لإشعار النافذة الرئيسية بالتحديث
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"حدث خطأ أثناء الحفظ: {ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void FilePathTextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {

        }
    }
}