using System.Windows;
using System.Windows.Controls;
using EmployeeManagment.Data;
using EmployeeManagment.Helpers;
using EmployeeManagment.Models;
using EmployeeManagment.Services;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagment.Views;

public partial class RewardsView : UserControl
{
    private readonly PointsService _pointsService = new();
    private readonly RewardService _rewardService = new();

    public RewardsView()
    {
        InitializeComponent();
        var years = Enumerable.Range(DateTime.Now.Year - 5, 11).ToList();
        YearComboBox.ItemsSource = years;
        YearComboBox.SelectedItem = DateTime.Now.Year;
        RewardYearCombo.ItemsSource = years.ToList();
        RewardYearCombo.SelectedItem = DateTime.Now.Year;
        Loaded += async (_, _) =>
        {
            await LoadPointsAsync();
            await LoadRewardsAsync();
        };
    }

    private int SelectedYear => YearComboBox.SelectedItem is int y ? y : DateTime.Now.Year;
    private int SelectedRewardYear => RewardYearCombo.SelectedItem is int y ? y : DateTime.Now.Year;

    private async Task LoadPointsAsync()
    {
        using var context = new AppDbContext();
        var query = context.PointLedgers
            .Include(p => p.Employee)
            .Include(p => p.PointType)
            .Where(p => p.Year == SelectedYear);

        var search = PointsSearch.Text?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Employee!.Name.Contains(search));

        var items = await query.OrderByDescending(p => p.CreatedAt).Take(500).ToListAsync();
        PointsGrid.ItemsSource = items;
        StatPoints.Text = items.Sum(p => p.SignedPoints).ToString();
    }

    private async Task LoadRewardsAsync()
    {
        using var context = new AppDbContext();
        var items = await context.AnnualRewardPayouts
            .Include(p => p.Employee)
            .Where(p => p.Year == SelectedRewardYear)
            .OrderBy(p => p.Employee!.Name)
            .ToListAsync();
        RewardsGrid.ItemsSource = items;
        StatRewards.Text = items.Sum(p => p.TotalAmount).ToString("N0");
        StatPaid.Text = items.Sum(p => p.PaidAmount).ToString("N0");
        StatRemaining.Text = items.Sum(p => p.Remaining).ToString("N0");
    }

    private async void YearChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded) await LoadPointsAsync();
    }

    private async void RewardYearChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded) await LoadRewardsAsync();
    }

    private async void PointsSearchChanged(object sender, TextChangedEventArgs e)
    {
        if (IsLoaded) await LoadPointsAsync();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadPointsAsync();
    private async void RefreshRewards_Click(object sender, RoutedEventArgs e) => await LoadRewardsAsync();

    private async void AddPoints_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new PointEntryDialog { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) await LoadPointsAsync();
    }

    private async void CalculateAll_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!UiHelper.Confirm($"احتساب مكافآت سنة {SelectedRewardYear} لجميع الموظفين النشطين؟"))
                return;
            await _rewardService.CalculateAllForYearAsync(SelectedRewardYear);
            UiHelper.Success("تم الاحتساب");
            await LoadRewardsAsync();
        }
        catch (Exception ex) { UiHelper.Handle(ex); }
    }

    private async void Approve_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: AnnualRewardPayout payout }) return;
        try
        {
            await _rewardService.ApproveAsync(payout.AnnualRewardPayoutId);
            UiHelper.Success("تم الاعتماد");
            await LoadRewardsAsync();
        }
        catch (Exception ex) { UiHelper.Handle(ex); }
    }

    private async void PayReward_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: AnnualRewardPayout payout }) return;
        try
        {
            var dialog = new PaymentDialog(payout.Employee?.Name ?? "موظف",
                payout.TotalAmount, payout.PaidAmount, payout.Remaining)
            { Owner = Window.GetWindow(this) };
            if (dialog.ShowDialog() != true) return;
            await _rewardService.PayAsync(payout.AnnualRewardPayoutId, dialog.PaymentAmount, dialog.PaymentDate, dialog.Notes);
            UiHelper.Success("تم تسديد المكافأة");
            await LoadRewardsAsync();
        }
        catch (Exception ex) { UiHelper.Handle(ex); }
    }
}
