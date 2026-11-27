using System.Globalization;
using System.Windows;
using EmployeeManagment.Helpers;

namespace EmployeeManagment.Views;

public partial class PaymentDialog : Window
{
    public decimal PaymentAmount { get; private set; }
    public DateTime PaymentDate { get; private set; }
    public string? Notes { get; private set; }

    private readonly decimal _remaining;

    public PaymentDialog(string employeeName, decimal totalDue, decimal paid, decimal remaining)
    {
        InitializeComponent();
        EmployeeNameText.Text = employeeName;
        TotalText.Text = totalDue.ToString("N2");
        PaidText.Text = paid.ToString("N2");
        RemainingText.Text = remaining.ToString("N2");
        _remaining = remaining;
        AmountTextBox.Text = remaining.ToString("N2");
        PaymentDatePicker.SelectedDate = DateTime.Today;
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (!decimal.TryParse(AmountTextBox.Text.Replace(",", ""), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount)
            && !decimal.TryParse(AmountTextBox.Text, out amount))
        {
            UiHelper.Warning("أدخل مبلغاً صالحاً");
            return;
        }

        if (amount <= 0)
        {
            UiHelper.Warning("المبلغ يجب أن يكون أكبر من صفر");
            return;
        }

        if (amount > _remaining)
        {
            UiHelper.Warning($"لا يمكن تسديد مبلغ أكبر من المتبقي ({_remaining:N2})");
            return;
        }

        PaymentAmount = Math.Round(amount, 2);
        PaymentDate = PaymentDatePicker.SelectedDate ?? DateTime.Today;
        Notes = string.IsNullOrWhiteSpace(NotesTextBox.Text) ? null : NotesTextBox.Text.Trim();
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
