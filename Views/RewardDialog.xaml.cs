using System.Windows;
using System.Windows.Controls;
using EmployeeManagment.Data;
using EmployeeManagment.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Views;

public partial class RewardDialog : Window
{
    private readonly AnnualReward? _reward;
    private readonly bool _isEdit;

    public RewardDialog(AnnualReward? reward = null)
    {
        InitializeComponent();
        _reward = reward;
        _isEdit = reward != null;

        InitializeYearComboBox();
        LoadEmployees();

        if (_isEdit && _reward != null)
        {
            HeaderText.Text = "تعديل بيانات النقاط";
            LoadRewardData();
        }
    }

    private void InitializeYearComboBox()
    {
        var currentYear = DateTime.Now.Year;
        var years = Enumerable.Range(currentYear - 5, 11).ToList();
        YearComboBox.ItemsSource = years;
        YearComboBox.SelectedItem = currentYear;
    }

    private async void LoadEmployees()
    {
        using var context = new AppDbContext();
        var employees = await context.Employees.Where(e => e.IsActive).OrderBy(e => e.Name).ToListAsync();
        EmployeeComboBox.ItemsSource = employees;

        if (_reward != null)
        {
            EmployeeComboBox.SelectedItem = employees.FirstOrDefault(e => e.EmployeeId == _reward.EmployeeId);
        }
    }

    private void LoadRewardData()
    {
        if (_reward == null) return;

        YearComboBox.SelectedItem = _reward.Year;
        PointsTextBox.Text = _reward.Points.ToString();
        NotesTextBox.Text = _reward.Notes;

        foreach (ComboBoxItem item in PointTypeComboBox.Items)
        {
            if (item.Tag.ToString() == _reward.PointType.ToString())
            {
                PointTypeComboBox.SelectedItem = item;
                break;
            }
        }
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!ValidateInputs())
            return;

        using var context = new AppDbContext();

        if (_isEdit && _reward != null)
        {
            var existing = await context.AnnualRewards.FindAsync(_reward.RewardId);
            if (existing != null)
            {
                UpdateRewardData(existing);
            }
        }
        else
        {
            var newReward = new AnnualReward { RecordedDate = DateTime.Now };
            UpdateRewardData(newReward);
            context.AnnualRewards.Add(newReward);
        }

        await context.SaveChangesAsync();
        MessageBox.Show("تم الحفظ بنجاح", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
        DialogResult = true;
        Close();
    }

    private void UpdateRewardData(AnnualReward reward)
    {
        reward.EmployeeId = ((Employee)EmployeeComboBox.SelectedItem).EmployeeId;
        reward.Year = (int)YearComboBox.SelectedItem;
        reward.Points = int.Parse(PointsTextBox.Text);
        reward.Notes = NotesTextBox.Text.Trim();

        if (PointTypeComboBox.SelectedItem is ComboBoxItem item)
        {
            reward.PointType = Enum.Parse<PointType>(item.Tag.ToString()!);
        }
    }

    private bool ValidateInputs()
    {
        if (EmployeeComboBox.SelectedItem == null)
        {
            MessageBox.Show("الرجاء اختيار العامل", "خطأ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (!int.TryParse(PointsTextBox.Text, out _))
        {
            MessageBox.Show("الرجاء إدخال نقاط صحيحة", "خطأ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        return true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
