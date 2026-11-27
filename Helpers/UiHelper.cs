using System.Windows;

namespace EmployeeManagment.Helpers;

public static class UiHelper
{
    public static void Success(string message, string title = "نجاح")
        => MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);

    public static void Error(string message, string title = "خطأ")
        => MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);

    public static void Warning(string message, string title = "تنبيه")
        => MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);

    public static bool Confirm(string message, string title = "تأكيد")
        => MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    public static void Handle(Exception ex)
    {
        if (ex is UnauthorizedAccessException)
            Warning(ex.Message, "صلاحيات");
        else
            Error(ex.Message);
    }
}
