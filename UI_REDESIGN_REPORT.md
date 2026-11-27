# تقرير إعادة التصميم UI/UX — برنامج حامد

## المكونات المشتركة الجديدة
- [`Styles/Themes/LightTheme.xaml`](Styles/Themes/LightTheme.xaml) و [`Styles/Themes/DarkTheme.xaml`](Styles/Themes/DarkTheme.xaml)
- [`Styles/ModernStyles.xaml`](Styles/ModernStyles.xaml): بطاقات، أزرار، جداول، حقول، تبويبات، عناوين صفحات، أزرار تنقل
- [`Services/ThemeService.cs`](Services/ThemeService.cs): تبديل Light/Dark مع حفظ الاختيار محلياً
- [`Helpers/PageActiveConverter.cs`](Helpers/PageActiveConverter.cs)

## الصفحات المعاد تصميمها
| الصفحة | التغيير |
|---|---|
| LoginWindow | بطاقة تسجيل دخول Premium بتدرج Primary/Secondary |
| MainWindow | Sidebar مجموعات + طي/توسيع + تمييز الصفحة النشطة + شريط علوي |
| DashboardView | **جديدة**: ترحيب، ساعة، 8 بطاقات إحصائية، 4 Charts حقيقية، جداول أنشطة |
| Employees / Attendance / Payroll / Loans / Rewards / Settings / Reports / Leaves / Admins | عناوين وصفية + خلفيات/بطاقات من Design System |
| PaymentDialog | Dialog موحّد بطراز البطاقات الحديثة |

## Dashboard — مصادر البيانات الحقيقية
- إحصائيات الموظفين والحضور من `Attendances` / `Employees`
- الرواتب من `PayrollItems`
- الأقساط من `LoanInstallments`
- المكافآت من `AnnualRewardPayouts`
- الرسوم عبر `LiveChartsCore.SkiaSharpView.WPF`

## Dark Mode
- تبديل من الشريط العلوي أو أسفل Sidebar
- يُحفظ في `%LocalAppData%/EmployeeManagment/theme.txt`

## ما لم يُغيَّر (حسب القيود)
- منطق الأعمال، المعادلات المالية، قاعدة البيانات، الصلاحيات، أسماء الخدمات

## ملاحظات متبقية
- خط Cairo/Tajawal غير مضمّن كملف؛ النظام يستخدم `Segoe UI, Tahoma` بأحجام أكبر (يمكن إضافة ملفات الخط لاحقاً)
- بعض الصفحات القديمة ما زالت تحتفظ بأزرار صف داخلية بأسلوب سابق جزئياً، لكنها ترث الجداول/الخلفيات الجديدة
- إشعارات Dashboard حالياً رسالة معلوماتية عامة (واجهة فقط)

## التحقق
- `dotnet build` نجح بدون أخطاء بعد إعادة التصميم
