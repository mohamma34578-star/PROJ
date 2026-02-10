using System;
using System.Data.SQLite;
using WatthaqArchiveSystem.Models;

namespace WatthaqArchiveSystem.Services
{
    public class AuthService
    {
        public static User CurrentUser { get; private set; }

        // نتيجة تغيير كلمة المرور
        public class PasswordChangeResult
        {
            public bool Success { get; set; }
            public string Message { get; set; } = "";
        }

        public static bool Login(string password)
        {
            using (var connection = DatabaseService.GetConnection())
            {
                connection.Open();

                string query = @"
                    SELECT Id, Username, FullName, Role, IsActive 
                    FROM Users 
                    WHERE Password = @password AND IsActive = 1
                    LIMIT 1";

                int userId = 0;

                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@password", password);

                    using (var reader = command.ExecuteReader())
                    {
                        if (!reader.Read())
                            return false;

                        userId = reader.GetInt32(0);

                        CurrentUser = new User
                        {
                            Id = userId,
                            Username = reader.GetString(1),
                            FullName = reader.GetString(2),
                            Role = reader.GetString(3),
                            IsActive = reader.GetInt32(4) == 1
                        };
                    } // ✅ هنا انغلق الـ reader (مهم)
                }

                // ✅ تحديث LastLogin بنفس الاتصال وبعد اغلاق الـ reader (يمنع database is locked)
                UpdateLastLogin(connection, userId);

                return true;
            }
        }

        // تحديث آخر تسجيل دخول (بنفس الاتصال)
        private static void UpdateLastLogin(SQLiteConnection connection, int userId)
        {
            string query = "UPDATE Users SET LastLoginDate = @date WHERE Id = @id";

            using (var command = new SQLiteCommand(query, connection))
            {
                command.Parameters.AddWithValue("@date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                command.Parameters.AddWithValue("@id", userId);
                command.ExecuteNonQuery();
            }
        }

        // ✅ تغيير كلمة المرور للمستخدم الحالي
        public static PasswordChangeResult ChangePassword(string currentPassword, string newPassword)
        {
            if (CurrentUser == null)
                return new PasswordChangeResult { Success = false, Message = "لا يوجد مستخدم مسجل دخول" };

            if (string.IsNullOrWhiteSpace(currentPassword) || string.IsNullOrWhiteSpace(newPassword))
                return new PasswordChangeResult { Success = false, Message = "الرجاء ملء جميع الحقول" };

            using (var con = DatabaseService.GetConnection())
            {
                con.Open();

                // تحقق من كلمة المرور الحالية
                using (var checkCmd = new SQLiteCommand(
                    "SELECT COUNT(1) FROM Users WHERE Id=@id AND Password=@pass AND IsActive=1", con))
                {
                    checkCmd.Parameters.AddWithValue("@id", CurrentUser.Id);
                    checkCmd.Parameters.AddWithValue("@pass", currentPassword);

                    long exists = (long)checkCmd.ExecuteScalar();
                    if (exists == 0)
                        return new PasswordChangeResult { Success = false, Message = "كلمة المرور الحالية غير صحيحة" };
                }

                // تحديث كلمة المرور
                using (var updateCmd = new SQLiteCommand(
                    "UPDATE Users SET Password=@newPass WHERE Id=@id", con))
                {
                    updateCmd.Parameters.AddWithValue("@newPass", newPassword);
                    updateCmd.Parameters.AddWithValue("@id", CurrentUser.Id);
                    updateCmd.ExecuteNonQuery();
                }

                return new PasswordChangeResult { Success = true, Message = "تم تحديث كلمة المرور بنجاح ✅" };
            }
        }

        public static void Logout()
        {
            CurrentUser = null;
        }
    }
}
