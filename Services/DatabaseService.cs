using System;
using System.Data.SQLite;
using System.IO;

namespace WatthaqArchiveSystem.Services
{
    public class DatabaseService
    {
        private static string _dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "WatthaqDB.db");
        private static string _connectionString = $"Data Source={_dbPath};Version=3;";

        public static void InitializeDatabase()
        {
            if (!File.Exists(_dbPath))
            {
                SQLiteConnection.CreateFile(_dbPath);
                CreateTables();
                InsertDefaultData();
            }
        }

        private static void CreateTables()
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                // جدول المستخدمين
                string createUsersTable = @"
                    CREATE TABLE IF NOT EXISTS Users (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Username TEXT NOT NULL UNIQUE,
                        Password TEXT NOT NULL,
                        FullName TEXT NOT NULL,
                        Role TEXT NOT NULL,
                        IsActive INTEGER DEFAULT 1,
                        CreatedDate TEXT NOT NULL,
                        LastLoginDate TEXT
                    )";

                // جدول الفئات
                string createCategoriesTable = @"
                    CREATE TABLE IF NOT EXISTS Categories (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Name TEXT NOT NULL UNIQUE,
                        Description TEXT,
                        Color TEXT,
                        CreatedDate TEXT NOT NULL,
                        IsActive INTEGER DEFAULT 1
                    )";

                // جدول الوثائق
                string createDocumentsTable = @"
                    CREATE TABLE IF NOT EXISTS Documents (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Title TEXT NOT NULL,
                        Description TEXT,
                        CategoryId INTEGER NOT NULL,
                        FilePath TEXT NOT NULL,
                        FileType TEXT,
                        FileSize INTEGER,
                        CreatedDate TEXT NOT NULL,
                        ModifiedDate TEXT,
                        CreatedBy INTEGER NOT NULL,
                        Tags TEXT,
                        FOREIGN KEY (CategoryId) REFERENCES Categories(Id),
                        FOREIGN KEY (CreatedBy) REFERENCES Users(Id)
                    )";

                using (var command = new SQLiteCommand(connection))
                {
                    command.CommandText = createUsersTable;
                    command.ExecuteNonQuery();

                    command.CommandText = createCategoriesTable;
                    command.ExecuteNonQuery();

                    command.CommandText = createDocumentsTable;
                    command.ExecuteNonQuery();
                }
            }
        }

        private static void InsertDefaultData()
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                // إضافة مستخدم افتراضي (admin/admin)
                string insertAdmin = @"
                    INSERT INTO Users (Username, Password, FullName, Role, CreatedDate)
                    VALUES ('admin', 'admin', 'المدير العام', 'Admin', @date)";

                // إضافة فئات افتراضية
                string insertCategory1 = @"
                    INSERT INTO Categories (Name, Description, Color, CreatedDate)
                    VALUES ('وثائق رسمية', 'الوثائق والمستندات الرسمية', '#3498DB', @date)";

                string insertCategory2 = @"
                    INSERT INTO Categories (Name, Description, Color, CreatedDate)
                    VALUES ('عقود', 'العقود والاتفاقيات', '#27AE60', @date)";

                string insertCategory3 = @"
                    INSERT INTO Categories (Name, Description, Color, CreatedDate)
                    VALUES ('تقارير', 'التقارير والدراسات', '#E74C3C', @date)";

                using (var command = new SQLiteCommand(connection))
                {
                    command.CommandText = insertAdmin;
                    command.Parameters.AddWithValue("@date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    command.ExecuteNonQuery();

                    command.CommandText = insertCategory1;
                    command.ExecuteNonQuery();

                    command.CommandText = insertCategory2;
                    command.ExecuteNonQuery();

                    command.CommandText = insertCategory3;
                    command.ExecuteNonQuery();
                }
            }
        }

        public static SQLiteConnection GetConnection()
        {
            return new SQLiteConnection(_connectionString + ";Busy Timeout=5000;");
        }

    }
}