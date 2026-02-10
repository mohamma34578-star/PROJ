using System;
using System.Collections.ObjectModel;
using System.Data.SQLite;
using System.Windows;
using System.Windows.Controls;
using WatthaqArchiveSystem.Models;
using WatthaqArchiveSystem.Services;

namespace WatthaqArchiveSystem.Views
{
    public partial class CategoryManagementWindow : Window
    {
        private ObservableCollection<Category> _categories;
        private Category _selectedCategory;

        public CategoryManagementWindow()
        {
            InitializeComponent();
            LoadCategories();
        }

        private void LoadCategories()
        {
            _categories = new ObservableCollection<Category>();
            try
            {
                using (var connection = DatabaseService.GetConnection())
                {
                    connection.Open();
                    string query = "SELECT * FROM Categories WHERE IsActive = 1";
                    using (var command = new SQLiteCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            _categories.Add(new Category
                            {
                                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                Name = reader.GetString(reader.GetOrdinal("Name")),
                                Description = reader.IsDBNull(reader.GetOrdinal("Description")) ? "" : reader.GetString(reader.GetOrdinal("Description")),
                                Color = reader.IsDBNull(reader.GetOrdinal("Color")) ? "#3498DB" : reader.GetString(reader.GetOrdinal("Color"))
                            });
                        }
                    }
                }
                CategoriesGrid.ItemsSource = _categories;
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطأ في تحميل الفئات: " + ex.Message);
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameTextBox.Text))
            {
                MessageBox.Show("يرجى إدخال اسم الفئة");
                return;
            }


            try
            {
                using (var connection = DatabaseService.GetConnection())
                {
                    connection.Open();
                    string query;

                    if (_selectedCategory == null) // إضافة جديدة
                    {
                        query = @"INSERT INTO Categories (Name, Description, Color, CreatedDate, IsActive) 
                                  VALUES (@Name, @Desc, @Color, @Date, 1)";
                    }
                    else // تعديل
                    {
                        query = @"UPDATE Categories 
                                  SET Name=@Name, Description=@Desc, Color=@Color 
                                  WHERE Id=@Id";
                    }

                    using (var command = new SQLiteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Name", NameTextBox.Text);
                        command.Parameters.AddWithValue("@Desc", DescriptionTextBox.Text);

                        if (_selectedCategory == null)
                        {
                            command.Parameters.AddWithValue("@Date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        }
                        else
                        {
                            command.Parameters.AddWithValue("@Id", _selectedCategory.Id);
                        }

                        command.ExecuteNonQuery();
                    }
                }

                LoadCategories();
                ClearInputs();
                MessageBox.Show("تم الحفظ بنجاح");
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطأ أثناء الحفظ: " + ex.Message);
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedCategory == null) return;

            if (MessageBox.Show("هل أنت متأكد من حذف هذه الفئة؟", "تأكيد", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                using (var connection = DatabaseService.GetConnection())
                {
                    connection.Open();
                    // الحذف الناعم (Soft Delete) للحفاظ على سلامة الوثائق المرتبطة
                    string query = "UPDATE Categories SET IsActive = 0 WHERE Id = @Id";
                    using (var command = new SQLiteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Id", _selectedCategory.Id);
                        command.ExecuteNonQuery();
                    }
                }
                LoadCategories();
                ClearInputs();
            }
        }

        private void CategoriesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CategoriesGrid.SelectedItem is Category cat)
            {
                _selectedCategory = cat;
                NameTextBox.Text = cat.Name;
                DescriptionTextBox.Text = cat.Description;
                SaveButton.Content = "تعديل الفئة";

               
            }
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            ClearInputs();
        }

        private void ClearInputs()
        {
            NameTextBox.Text = "";
            DescriptionTextBox.Text = "";
            _selectedCategory = null;
            SaveButton.Content = "حفظ الفئة";
            CategoriesGrid.SelectedItem = null;
        }
    }
}