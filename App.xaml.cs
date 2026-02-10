using System.Windows;
using WatthaqArchiveSystem.Services;

namespace WatthaqArchiveSystem
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // تهيئة قاعدة البيانات + إنشاء الجداول
            DatabaseService.InitializeDatabase();
        }
    }
}
