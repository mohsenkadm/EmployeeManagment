using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using EmployeeManagment.Services;

namespace EmployeeManagment.Views;

public partial class PayrollDistributeDialog : Window
{
    private readonly ObservableCollection<SelectablePayrollItem> _items;

    public IReadOnlyList<int> SelectedEmployeeIds { get; private set; } = Array.Empty<int>();

    public PayrollDistributeDialog(IEnumerable<PayrollPreviewItem> preview, string periodLabel)
    {
        InitializeComponent();
        PeriodText.Text = periodLabel;

        _items = new ObservableCollection<SelectablePayrollItem>(
            preview.Select(p =>
            {
                var row = new SelectablePayrollItem(p);
                row.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(SelectablePayrollItem.IsSelected))
                        RefreshSummary();
                };
                return row;
            }));

        EmployeesGrid.ItemsSource = _items;
        RefreshSummary();
    }

    private void RefreshSummary()
    {
        var selected = _items.Where(i => i.IsSelected).ToList();
        StatSelected.Text = selected.Count.ToString("N0");
        StatNet.Text = selected.Sum(i => i.NetSalary).ToString("N0");
        StatLate.Text = selected.Sum(i => i.LateDeductions).ToString("N0");
        StatOt.Text = selected.Sum(i => i.OvertimeBonuses).ToString("N0");
        SummaryText.Text = $"عرض { _items.Count:N0} موظفاً — المحدد {selected.Count:N0}";
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var item in _items) item.IsSelected = true;
        RefreshSummary();
    }

    private void ClearAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var item in _items) item.IsSelected = false;
        RefreshSummary();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        SelectedEmployeeIds = _items.Where(i => i.IsSelected).Select(i => i.EmployeeId).ToList();
        if (SelectedEmployeeIds.Count == 0)
        {
            MessageBox.Show("حدد موظفاً واحداً على الأقل", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private sealed class SelectablePayrollItem : INotifyPropertyChanged
    {
        private bool _isSelected;

        public SelectablePayrollItem(PayrollPreviewItem source)
        {
            EmployeeId = source.EmployeeId;
            EmployeeName = source.EmployeeName;
            BaseSalary = source.BaseSalary;
            PresentDays = source.PresentDays;
            AbsentDays = source.AbsentDays;
            LateDeductions = source.LateDeductions;
            OvertimeBonuses = source.OvertimeBonuses;
            LoanDeductions = source.LoanDeductions;
            NetSalary = source.NetSalary;
            _isSelected = source.IsSelected;
        }

        public int EmployeeId { get; }
        public string EmployeeName { get; }
        public decimal BaseSalary { get; }
        public int PresentDays { get; }
        public int AbsentDays { get; }
        public decimal LateDeductions { get; }
        public decimal OvertimeBonuses { get; }
        public decimal LoanDeductions { get; }
        public decimal NetSalary { get; }

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected == value) return;
                _isSelected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
