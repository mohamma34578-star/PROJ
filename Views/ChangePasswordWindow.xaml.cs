using System.Windows;
using WatthaqArchiveSystem.Services;

namespace WatthaqArchiveSystem.Views
{
    public partial class ChangePasswordWindow : Window
    {
        public ChangePasswordWindow()
        {
            InitializeComponent();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
{
    try
    {

        string current = CurrentPasswordBox.Password;
        string newPass = NewPasswordBox.Password;
        string confirm = ConfirmPasswordBox.Password;


        var result = AuthService.ChangePassword(current, newPass);

        MessageBox.Show($"Result: {result.Success} - {result.Message}");
    }
    catch (Exception ex)
    {
        MessageBox.Show(ex.ToString(), "EXCEPTION");
    }
}


        private void Cancel_Click(object sender, RoutedEventArgs e) => Close();
        private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

        private void ShowError(string msg)
        {
            ErrorMessage.Text = msg;
            ErrorMessage.Visibility = Visibility.Visible;
        }

        private void ShowSuccess(string msg)
        {
            SuccessMessage.Text = msg;
            SuccessMessage.Visibility = Visibility.Visible;
        }

        private void HideMessages()
        {
            ErrorMessage.Visibility = Visibility.Collapsed;
            SuccessMessage.Visibility = Visibility.Collapsed;
        }
    }
}
