using System.Text;
using System.Windows;
using System.Windows.Controls;
using EmployeeManagment.Helpers;
using EmployeeManagment.Models;
using EmployeeManagment.Services;

namespace EmployeeManagment.Views;

public partial class SettingsView : UserControl
{
    private readonly SettingsService _settingsService = new();

    public SettingsView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var settings = await _settingsService.GetAsync();
        StartTimeBox.Text = settings.WorkStartTime.ToString(@"hh\:mm");
        EndTimeBox.Text = settings.WorkEndTime.ToString(@"hh\:mm");
        GraceBox.Text = settings.LateGraceMinutes.ToString();
        OtGraceBox.Text = settings.OvertimeGraceMinutes.ToString();
        DefaultLateBox.Text = settings.DefaultLateDeductionAmount.ToString();
        DefaultOtBox.Text = settings.DefaultOvertimeHourAmount.ToString();
        PointPriceBox.Text = settings.PointPrice.ToString();

        var rules = await _settingsService.GetLateRulesAsync();
        var sb = new StringBuilder();
        foreach (var r in rules)
            sb.AppendLine($"{r.FromMinutes}|{(r.ToMinutes?.ToString() ?? "")}|{r.DeductionAmount}");
        RulesBox.Text = sb.ToString();
    }

    private async void SaveSettings_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!TimeSpan.TryParse(StartTimeBox.Text, out var start) || !TimeSpan.TryParse(EndTimeBox.Text, out var end))
            {
                UiHelper.Warning("صيغة الوقت غير صحيحة");
                return;
            }

            var settings = new SystemSettings
            {
                WorkStartTime = start,
                WorkEndTime = end,
                LateGraceMinutes = int.Parse(GraceBox.Text),
                OvertimeGraceMinutes = int.Parse(OtGraceBox.Text),
                DefaultLateDeductionAmount = decimal.Parse(DefaultLateBox.Text),
                DefaultOvertimeHourAmount = decimal.Parse(DefaultOtBox.Text),
                PointPrice = decimal.Parse(PointPriceBox.Text)
            };
            await _settingsService.SaveSettingsAsync(settings);
            UiHelper.Success("تم حفظ الإعدادات");
        }
        catch (Exception ex) { UiHelper.Handle(ex); }
    }

    private async void SaveRules_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var rules = new List<LateDeductionRule>();
            foreach (var line in RulesBox.Text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var parts = line.Split('|');
                if (parts.Length < 3) continue;
                rules.Add(new LateDeductionRule
                {
                    FromMinutes = int.Parse(parts[0]),
                    ToMinutes = string.IsNullOrWhiteSpace(parts[1]) ? null : int.Parse(parts[1]),
                    DeductionAmount = decimal.Parse(parts[2])
                });
            }
            await _settingsService.SaveLateRulesAsync(rules);
            UiHelper.Success("تم حفظ قواعد التأخير");
        }
        catch (Exception ex) { UiHelper.Handle(ex); }
    }
}
