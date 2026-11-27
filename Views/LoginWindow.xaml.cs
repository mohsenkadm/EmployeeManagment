using System.Windows;
using EmployeeManagment.Services;

namespace EmployeeManagment.Views;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
    }

    private async void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        ErrorMessage.Visibility = Visibility.Collapsed;

        var username = UsernameTextBox.Text.Trim();
        var password = PasswordBox.Password;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            ErrorMessage.Text = "الرجاء إدخال اسم المستخدم وكلمة المرور";
            ErrorMessage.Visibility = Visibility.Visible;
            return;
        }

        var admin = await AuthService.LoginAsync(username, password);

        if (admin != null)
        {
            var mainWindow = new MainWindow();
            mainWindow.Show();
            this.Close();
        }
        else
        {
            ErrorMessage.Text = "اسم المستخدم أو كلمة المرور غير صحيحة";
            ErrorMessage.Visibility = Visibility.Visible;
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Application.Current.Shutdown();
    }
}
