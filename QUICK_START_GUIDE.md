# 🎨 تطبيق التصميم الحديث - دليل سريع

## ✅ ما تم إنجازه

1. ✅ إنشاء ملف الأنماط الحديثة `Styles/ModernStyles.xaml`
2. ✅ إضافة الأنماط إلى `App.xaml`
3. ✅ إنشاء ملف `ReportsView_MODERN.xaml` الجديد
4. ✅ إنشاء دليل شامل `DESIGN_IMPROVEMENTS_GUIDE.md`

---

## 🚀 الخطوات السريعة للتطبيق

### 1. واجهة التقارير (ReportsView)

#### الخطوة الأولى: استبدال محتوى XAML
1. افتح ملف `Views/ReportsView.xaml`
2. احذف كل المحتوى القديم
3. انسخ المحتوى من ملف `ReportsView_MODERN.xaml` (الموجود في المجلد الرئيسي)
4. الصق المحتوى في ملف `Views/ReportsView.xaml`

#### الخطوة الثانية: إضافة Event Handlers
أضف هذه الدوال في ملف `Views/ReportsView.xaml.cs`:

```csharp
private void UserControl_Loaded(object sender, RoutedEventArgs e)
{
    var storyboard = (Storyboard)FindResource("SlideInAnimation");
    storyboard.Begin(this);
    LoadAllEmployees_Click(null, null);
}

// Employees
private async void LoadAllEmployees_Click(object sender, RoutedEventArgs e)
{
    using var context = new AppDbContext();
    var employees = await context.Employees.OrderBy(e => e.Name).ToListAsync();
    EmployeesDataGrid.ItemsSource = employees;
}

private async void LoadActiveEmployees_Click(object sender, RoutedEventArgs e)
{
    using var context = new AppDbContext();
    var employees = await context.Employees.Where(e => e.IsActive).OrderBy(e => e.Name).ToListAsync();
    EmployeesDataGrid.ItemsSource = employees;
}

private void ExportEmployees_Click(object sender, RoutedEventArgs e)
{
    var employees = EmployeesDataGrid.ItemsSource as List<Employee>;
    if (employees == null || !employees.Any())
    {
        MessageBox.Show("لا توجد بيانات لتصديرها", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
        return;
    }

    var workbook = new XLWorkbook();
    var worksheet = workbook.Worksheets.Add("الموظفين");
    
    worksheet.Cell(1, 1).Value = "الرقم";
    worksheet.Cell(1, 2).Value = "الاسم";
    worksheet.Cell(1, 3).Value = "رقم الهاتف";
    worksheet.Cell(1, 4).Value = "الراتب";
    worksheet.Cell(1, 5).Value = "عنوان العمل";
    worksheet.Cell(1, 6).Value = "نشط";

    var headerRow = worksheet.Range(1, 1, 1, 6);
    headerRow.Style.Font.Bold = true;
    headerRow.Style.Fill.BackgroundColor = XLColor.FromHtml("#4A90E2");
    headerRow.Style.Font.FontColor = XLColor.White;

    int row = 2;
    foreach (var emp in employees)
    {
        worksheet.Cell(row, 1).Value = emp.EmployeeId;
        worksheet.Cell(row, 2).Value = emp.Name;
        worksheet.Cell(row, 3).Value = emp.PhoneNumber;
        worksheet.Cell(row, 4).Value = emp.Salary;
        worksheet.Cell(row, 5).Value = emp.WorkAddress;
        worksheet.Cell(row, 6).Value = emp.IsActive ? "نعم" : "لا";
        row++;
    }

    worksheet.Columns().AdjustToContents();
    SaveWorkbook(workbook, "تقرير_الموظفين.xlsx");
}

// Attendance
private async void LoadAttendance_Click(object sender, RoutedEventArgs e)
{
    using var context = new AppDbContext();
    var query = context.Attendances.Include(a => a.Employee).AsQueryable();

    if (AttendanceFromDate.SelectedDate.HasValue)
        query = query.Where(a => a.Date >= AttendanceFromDate.SelectedDate.Value);
    if (AttendanceToDate.SelectedDate.HasValue)
        query = query.Where(a => a.Date <= AttendanceToDate.SelectedDate.Value);

    var attendances = await query.OrderByDescending(a => a.Date).ToListAsync();
    AttendanceDataGrid.ItemsSource = attendances;
}

private async void LoadAbsences_Click(object sender, RoutedEventArgs e)
{
    using var context = new AppDbContext();
    var query = context.Attendances.Include(a => a.Employee).Where(a => a.IsAbsent);

    if (AttendanceFromDate.SelectedDate.HasValue)
        query = query.Where(a => a.Date >= AttendanceFromDate.SelectedDate.Value);
    if (AttendanceToDate.SelectedDate.HasValue)
        query = query.Where(a => a.Date <= AttendanceToDate.SelectedDate.Value);

    var absences = await query.OrderByDescending(a => a.Date).ToListAsync();
    AttendanceDataGrid.ItemsSource = absences;
}

private async void LoadOvertime_Click(object sender, RoutedEventArgs e)
{
    using var context = new AppDbContext();
    var query = context.Attendances.Include(a => a.Employee)
        .Where(a => a.ExtraHours > 0 || a.LateMinutes > 0);

    if (AttendanceFromDate.SelectedDate.HasValue)
        query = query.Where(a => a.Date >= AttendanceFromDate.SelectedDate.Value);
    if (AttendanceToDate.SelectedDate.HasValue)
        query = query.Where(a => a.Date <= AttendanceToDate.SelectedDate.Value);

    var records = await query.OrderByDescending(a => a.Date).ToListAsync();
    AttendanceDataGrid.ItemsSource = records;
}

private void ExportAttendance_Click(object sender, RoutedEventArgs e)
{
    var attendances = AttendanceDataGrid.ItemsSource as List<Attendance>;
    if (attendances == null || !attendances.Any())
    {
        MessageBox.Show("لا توجد بيانات لتصديرها", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
        return;
    }

    var workbook = new XLWorkbook();
    var worksheet = workbook.Worksheets.Add("الحضور");
    
    worksheet.Cell(1, 1).Value = "التاريخ";
    worksheet.Cell(1, 2).Value = "اسم العامل";
    worksheet.Cell(1, 3).Value = "وقت الدخول";
    worksheet.Cell(1, 4).Value = "وقت الخروج";
    worksheet.Cell(1, 5).Value = "ساعات إضافية";
    worksheet.Cell(1, 6).Value = "دقائق التأخير";
    worksheet.Cell(1, 7).Value = "غائب";

    var headerRow = worksheet.Range(1, 1, 1, 7);
    headerRow.Style.Font.Bold = true;
    headerRow.Style.Fill.BackgroundColor = XLColor.FromHtml("#27AE60");
    headerRow.Style.Font.FontColor = XLColor.White;

    int row = 2;
    foreach (var att in attendances)
    {
        worksheet.Cell(row, 1).Value = att.Date.ToString("dd/MM/yyyy");
        worksheet.Cell(row, 2).Value = att.Employee?.Name ?? "";
        worksheet.Cell(row, 3).Value = att.CheckInTime?.ToString("HH:mm") ?? "";
        worksheet.Cell(row, 4).Value = att.CheckOutTime?.ToString("HH:mm") ?? "";
        worksheet.Cell(row, 5).Value = att.ExtraHours;
        worksheet.Cell(row, 6).Value = att.LateMinutes;
        worksheet.Cell(row, 7).Value = att.IsAbsent ? "نعم" : "لا";
        row++;
    }

    worksheet.Columns().AdjustToContents();
    SaveWorkbook(workbook, "تقرير_الحضور.xlsx");
}

// Loans
private async void LoadAllLoans_Click(object sender, RoutedEventArgs e)
{
    using var context = new AppDbContext();
    var loans = await context.Loans.Include(l => l.Employee).OrderByDescending(l => l.LoanDate).ToListAsync();
    LoansDataGrid.ItemsSource = loans;
}

private async void LoadUnpaidLoans_Click(object sender, RoutedEventArgs e)
{
    using var context = new AppDbContext();
    var loans = await context.Loans.Include(l => l.Employee)
        .Where(l => !l.IsFullyPaid).OrderByDescending(l => l.LoanDate).ToListAsync();
    LoansDataGrid.ItemsSource = loans;
}

private void ExportLoans_Click(object sender, RoutedEventArgs e)
{
    var loans = LoansDataGrid.ItemsSource as List<Loan>;
    if (loans == null || !loans.Any())
    {
        MessageBox.Show("لا توجد بيانات لتصديرها", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
        return;
    }

    var workbook = new XLWorkbook();
    var worksheet = workbook.Worksheets.Add("القروض");
    
    worksheet.Cell(1, 1).Value = "اسم العامل";
    worksheet.Cell(1, 2).Value = "المبلغ";
    worksheet.Cell(1, 3).Value = "المبلغ المسدد";
    worksheet.Cell(1, 4).Value = "المبلغ المتبقي";
    worksheet.Cell(1, 5).Value = "نوع القرض";
    worksheet.Cell(1, 6).Value = "تاريخ القرض";
    worksheet.Cell(1, 7).Value = "مسدد بالكامل";

    var headerRow = worksheet.Range(1, 1, 1, 7);
    headerRow.Style.Font.Bold = true;
    headerRow.Style.Fill.BackgroundColor = XLColor.FromHtml("#F39C12");
    headerRow.Style.Font.FontColor = XLColor.White;

    int row = 2;
    foreach (var loan in loans)
    {
        worksheet.Cell(row, 1).Value = loan.Employee?.Name ?? "";
        worksheet.Cell(row, 2).Value = loan.Amount;
        worksheet.Cell(row, 3).Value = loan.PaidAmount;
        worksheet.Cell(row, 4).Value = loan.Amount - loan.PaidAmount;
        worksheet.Cell(row, 5).Value = loan.LoanType.ToString();
        worksheet.Cell(row, 6).Value = loan.LoanDate.ToString("dd/MM/yyyy");
        worksheet.Cell(row, 7).Value = loan.IsFullyPaid ? "نعم" : "لا";
        row++;
    }

    worksheet.Columns().AdjustToContents();
    SaveWorkbook(workbook, "تقرير_القروض.xlsx");
}

// Leaves
private async void LoadAllLeaves_Click(object sender, RoutedEventArgs e)
{
    using var context = new AppDbContext();
    var leaves = await context.Leaves.Include(l => l.Employee).OrderByDescending(l => l.StartDate).ToListAsync();
    LeavesDataGrid.ItemsSource = leaves;
}

private async void LoadApprovedLeaves_Click(object sender, RoutedEventArgs e)
{
    using var context = new AppDbContext();
    var leaves = await context.Leaves.Include(l => l.Employee)
        .Where(l => l.IsApproved).OrderByDescending(l => l.StartDate).ToListAsync();
    LeavesDataGrid.ItemsSource = leaves;
}

private async void LoadPendingLeaves_Click(object sender, RoutedEventArgs e)
{
    using var context = new AppDbContext();
    var leaves = await context.Leaves.Include(l => l.Employee)
        .Where(l => !l.IsApproved).OrderByDescending(l => l.StartDate).ToListAsync();
    LeavesDataGrid.ItemsSource = leaves;
}

private void ExportLeaves_Click(object sender, RoutedEventArgs e)
{
    var leaves = LeavesDataGrid.ItemsSource as List<Leave>;
    if (leaves == null || !leaves.Any())
    {
        MessageBox.Show("لا توجد بيانات لتصديرها", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
        return;
    }

    var workbook = new XLWorkbook();
    var worksheet = workbook.Worksheets.Add("الإجازات");
    
    worksheet.Cell(1, 1).Value = "اسم العامل";
    worksheet.Cell(1, 2).Value = "نوع الإجازة";
    worksheet.Cell(1, 3).Value = "تاريخ البداية";
    worksheet.Cell(1, 4).Value = "تاريخ النهاية";
    worksheet.Cell(1, 5).Value = "عدد الأيام";
    worksheet.Cell(1, 6).Value = "معتمدة";

    var headerRow = worksheet.Range(1, 1, 1, 6);
    headerRow.Style.Font.Bold = true;
    headerRow.Style.Fill.BackgroundColor = XLColor.FromHtml("#8E44AD");
    headerRow.Style.Font.FontColor = XLColor.White;

    int row = 2;
    foreach (var leave in leaves)
    {
        worksheet.Cell(row, 1).Value = leave.Employee?.Name ?? "";
        worksheet.Cell(row, 2).Value = leave.LeaveType.ToString();
        worksheet.Cell(row, 3).Value = leave.StartDate.ToString("dd/MM/yyyy");
        worksheet.Cell(row, 4).Value = leave.EndDate.ToString("dd/MM/yyyy");
        worksheet.Cell(row, 5).Value = leave.TotalDays;
        worksheet.Cell(row, 6).Value = leave.IsApproved ? "نعم" : "لا";
        row++;
    }

    worksheet.Columns().AdjustToContents();
    SaveWorkbook(workbook, "تقرير_الإجازات.xlsx");
}

// Rewards
private async void LoadRewards_Click(object sender, RoutedEventArgs e)
{
    if (RewardsYearComboBox.SelectedItem == null) return;

    using var context = new AppDbContext();
    var selectedYear = (int)RewardsYearComboBox.SelectedItem;
    var rewards = await context.AnnualRewards.Include(r => r.Employee)
        .Where(r => r.Year == selectedYear).OrderBy(r => r.Employee!.Name).ToListAsync();
    RewardsDataGrid.ItemsSource = rewards;
}

private void RewardsYear_Changed(object sender, SelectionChangedEventArgs e)
{
    if (RewardsYearComboBox.SelectedItem != null)
        LoadRewards_Click(sender, null);
}

private void ExportRewards_Click(object sender, RoutedEventArgs e)
{
    var rewards = RewardsDataGrid.ItemsSource as List<AnnualReward>;
    if (rewards == null || !rewards.Any())
    {
        MessageBox.Show("لا توجد بيانات لتصديرها", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
        return;
    }

    var workbook = new XLWorkbook();
    var worksheet = workbook.Worksheets.Add("المكافآت السنوية");
    
    worksheet.Cell(1, 1).Value = "اسم العامل";
    worksheet.Cell(1, 2).Value = "السنة";
    worksheet.Cell(1, 3).Value = "نوع النقاط";
    worksheet.Cell(1, 4).Value = "النقاط";
    worksheet.Cell(1, 5).Value = "تاريخ التسجيل";

    var headerRow = worksheet.Range(1, 1, 1, 5);
    headerRow.Style.Font.Bold = true;
    headerRow.Style.Fill.BackgroundColor = XLColor.FromHtml("#C0392B");
    headerRow.Style.Font.FontColor = XLColor.White;

    int row = 2;
    foreach (var reward in rewards)
    {
        worksheet.Cell(row, 1).Value = reward.Employee?.Name ?? "";
        worksheet.Cell(row, 2).Value = reward.Year;
        worksheet.Cell(row, 3).Value = reward.PointType.ToString();
        worksheet.Cell(row, 4).Value = reward.Points;
        worksheet.Cell(row, 5).Value = reward.RecordedDate.ToString("dd/MM/yyyy");
        row++;
    }

    worksheet.Columns().AdjustToContents();
    var selectedYear = (int)RewardsYearComboBox.SelectedItem;
    SaveWorkbook(workbook, $"تقرير_المكافآت_{selectedYear}.xlsx");
}
```

---

## 🎯 النتيجة المتوقعة

بعد تطبيق التحديثات ستحصل على:

✅ **تصميم عصري وجميل** مع ألوان متناسقة
✅ **Animations سلسة** عند فتح الصفحات
✅ **Tabs منظمة** لكل نوع من التقارير
✅ **عرض البيانات مباشرة** في DataGrid
✅ **فلاتر ديناميكية** (الكل، النشطين، الغيابات، إلخ)
✅ **تصدير Excel** مع تنسيق جميل وملون
✅ **تأثيرات Hover** على الأزرار
✅ **تصميم responsive** ومريح للعين

---

## 📝 ملاحظات مهمة

1. **احذف الدوال القديمة** من `ReportsView.xaml.cs`:
   - ExportEmployeesReport_Click
   - ExportSalariesReport_Click
   - ExportAttendanceReport_Click
   - ExportAbsenceReport_Click
   - ExportOvertimeReport_Click
   - ExportLoansReport_Click
   - ExportUnpaidLoansReport_Click
   - ExportLeavesReport_Click
   - ExportRewardsReport_Click
   - ExportPointsByTypeReport_Click

2. **أضف الدوال الجديدة** الموضحة أعلاه

3. **اختبر التطبيق** بعد كل تعديل

---

## 🚀 لتطبيق التحسينات على باقي الواجهات

راجع ملف `DESIGN_IMPROVEMENTS_GUIDE.md` للحصول على:
- تحسينات LoginWindow
- تحسينات MainWindow
- تحسينات Dialogs
- تحسينات Views الأخرى

---

## 🎉 بالتوفيق!

النظام الآن جاهز بتصميم عصري وجميل مع جميع الوظائف المطلوبة!
