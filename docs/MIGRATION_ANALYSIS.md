# تحليل نظام WPF للترحيل إلى Web — برنامج حامد

**تاريخ التحليل:** 2026-11-28  
**المصدر:** `d:\projecthammed\EmployeeManagment`  
**الحالة:** مرحلة التحليل مكتملة — ممنوع حذف أو استبدال وظائف قبل إتمام النقل والاختبار

---

## 1. ملخص النظام الحالي

| البند | التفاصيل |
|---|---|
| الاسم التجاري | برنامج حامد — نظام إدارة الموظفين والحضور والرواتب |
| النوع | تطبيق سطح مكتب WPF Offline (جهاز واحد) |
| الإطار | .NET 10 (`net10.0-windows`) + WPF |
| قاعدة البيانات | SQL Server LocalDB — `EmployeeManagmentDB` |
| ORM | Entity Framework Core 10.0.0 |
| الواجهة | MaterialDesignThemes 5.4 + LiveCharts2 + ثيمات Light/Dark مخصصة |
| التصدير | ClosedXML (Excel فقط) — لا توجد طباعة ولا PDF حالياً |
| المصادقة | BCrypt.Net-Next — جدول `Admins` فقط (الموظفون لا يسجّلون دخولاً) |
| النمط المعماري | Shell بـ MVVM (`MainViewModel`) + أغلب الشاشات Code-Behind تتصل بـ EF مباشرة |
| الاتجاه | عربي RTL بالكامل |
| العملة / المقياس | مبالغ كبيرة (دينار عراقي ظاهرياً) — القيم الافتراضية 5000 للتأخير/الإضافي، سعر النقطة 1000 |

### ما ليس موجوداً في النظام الحالي
- لا يوجد مفهوم أقسام / إدارات / مناصب
- لا يوجد REST API أو طبقة Frontend منفصلة
- لا يوجد DI Container أو `appsettings`
- لا يوجد PDF أو واجهة طباعة (`PrintDialog`)
- لا يوجد مزامنة متعددة الأجهزة (Offline = LocalDB محلي)
- لا توجد إجراءات مخزنة أو SQL خام (عدا فهارس مفلترة في EF)

---

## 2. خريطة الشاشات والتنقل

### 2.1 تدفق الإقلاع
1. `App.xaml` → `StartupUri = Views/LoginWindow.xaml`
2. `App.OnStartup`: تهيئة الثيم → `Database.Migrate()` → إصلاحات بيانات عند الإقلاع → ترحيل نقاط قديمة
3. نجاح الدخول → `MainWindow` + `MainViewModel` → فتح `DashboardView` تلقائياً
4. الخروج → `AuthService.Logout` → إعادة فتح `LoginWindow`

### 2.2 هيكل التنقل (MainWindow)
- Sidebar عرض 280 يُطوى إلى 72
- Topbar: عنوان النظام + اسم المدير + تبديل الثيم
- المحتوى: `ContentControl` يحمّل `UserControl`
- لا يوجد `Frame` / `Page` / Ribbon

| المجموعة | الشاشة | الملف | الصلاحية المطلوبة |
|---|---|---|---|
| الرئيسية | لوحة التحكم | `Views/DashboardView.xaml` | بلا شرط |
| الموارد البشرية | الموظفون | `Views/EmployeesView.xaml` | `CanAccessEmployees` |
| الموارد البشرية | الحضور والغياب | `Views/AttendanceView.xaml` | `CanAccessAttendance` |
| الموارد البشرية | الإجازات | `Views/LeavesView.xaml` | `CanAccessLeaves` |
| المالية | الرواتب | `Views/PayrollView.xaml` | `CanAccessPayroll` |
| المالية | القروض والأقساط | `Views/LoansView.xaml` | `CanAccessLoans` |
| المالية | النقاط والمكافآت | `Views/RewardsView.xaml` | `CanAccessRewards` |
| النظام | التقارير | `Views/ReportsView.xaml` | `CanAccessReports` |
| النظام | الإعدادات | `Views/SettingsView.xaml` | `CanAccessSettings` |
| النظام | المديرين والصلاحيات | `Views/AdminsView.xaml` | `CanManageAdmins` |

### 2.3 جرد كامل للواجهات

#### نوافذ رئيسية
| # | الملف | النوع | الغرض |
|---|---|---|---|
| 1 | `Views/LoginWindow.xaml` | Window | تسجيل الدخول |
| 2 | `MainWindow.xaml` | Window | الغلاف الرئيسي |
| 3 | `Views/DashboardView.xaml` | UserControl | لوحة التحكم |
| 4 | `Views/EmployeesView.xaml` | UserControl | إدارة الموظفين |
| 5 | `Views/AttendanceView.xaml` | UserControl | الحضور والانصراف |
| 6 | `Views/LeavesView.xaml` | UserControl | الإجازات |
| 7 | `Views/PayrollView.xaml` | UserControl | توزيع الرواتب والتسديد |
| 8 | `Views/LoansView.xaml` | UserControl | القروض والأقساط |
| 9 | `Views/RewardsView.xaml` | UserControl | النقاط والمكافآت السنوية |
| 10 | `Views/ReportsView.xaml` | UserControl | التقارير وتصدير Excel |
| 11 | `Views/SettingsView.xaml` | UserControl | إعدادات الدوام والتأخير والنقاط |
| 12 | `Views/AdminsView.xaml` | UserControl | المديرون والصلاحيات |

#### حوارات (Dialogs)
| # | الملف | الغرض | يُفتح من |
|---|---|---|---|
| 13 | `EmployeeDialog.xaml` | إضافة/تعديل موظف | EmployeesView |
| 14 | `AttendanceQuickDialog.xaml` | حضور/انصراف/غياب جماعي | AttendanceView |
| 15 | `AttendanceDialog.xaml` | تسجيل/تعديل حضور فردي | AttendanceView |
| 16 | `LeaveDialog.xaml` | إضافة/تعديل إجازة | LeavesView |
| 17 | `LoanDialog.xaml` | إضافة قرض / تعديل ملاحظات | LoansView |
| 18 | `PaymentDialog.xaml` | تسديد (راتب/قسط/مكافأة) | Payroll / Loans / Rewards |
| 19 | `PayrollDistributeDialog.xaml` | تأكيد توزيع الرواتب | PayrollView |
| 20 | `PointEntryDialog.xaml` | إضافة نقاط يدوياً | RewardsView |
| 21 | `AdminDialog.xaml` | إضافة/تعديل مدير + صلاحيات | AdminsView |
| 22 | `RewardDialog.xaml` | **يتيم (Legacy)** — غير مستخدم | — |

#### أنماط
- `Styles/ModernStyles.xaml`
- `Styles/Themes/LightTheme.xaml`
- `Styles/Themes/DarkTheme.xaml`

#### ملفات مهملة
- `Views/ReportsView_New.xaml.cs` (فارغ)
- `RewardDialog` (غير مربوط بأي شاشة جديدة)
- جدول `AnnualRewards` (قديم — يُرحَّل إلى `PointLedgers`)

---

## 3. وظائف كل شاشة (تفصيلي)

### 3.1 تسجيل الدخول
- حقول: اسم المستخدم + كلمة المرور
- التحقق عبر `AuthService.LoginAsync` + BCrypt
- رسالة خطأ عربية عند الفشل
- لا يوجد قفل حساب / حد محاولات / Remember Me / انتهاء جلسة

### 3.2 لوحة التحكم
- ساعة حية + تاريخ عربي (`ar-IQ`) + ترحيب بالمدير
- جرس إشعارات: **شكلي فقط** (MessageBox ثابت)
- 8 بطاقات إحصائية قابلة للنقر (تنقل للشاشات):
  - إجمالي الموظفين، حاضرون اليوم، غائبون، متأخرون
  - إجمالي الرواتب، رواتب مدفوعة، أقساط متأخرة، مكافآت مستحقة
- 4 رسوم LiveCharts:
  - حضور/غياب آخر 7 أيام
  - صافي موزع vs مدفوع (6 أشهر)
  - حركة النقاط والمكافآت
  - Pie للأقساط (مسددة / متأخرة / مستحقة)
- 4 جداول مصغّرة (آخر 8) مع أزرار "عرض الكل"

### 3.3 الموظفون
- إحصائيات: الإجمالي / نشط / غير نشط / جدد هذا الشهر
- بحث فوري (اسم/هاتف/عنوان) + فلتر حالة
- ترقيم: 10 / 25 / 50 / 100
- CRUD: إضافة / تعديل / حذف (مع تأكيد + Audit)
- صلاحيات: Add / Edit / Delete Employee
- حقول الموظف: الاسم*، الهاتف، الراتب*، نوع الراتب (أسبوعي/شهري)، خصم تأخير افتراضي، قيمة ساعة إضافية، عنوان العمل، نشط

### 3.4 الحضور والانصراف
- إحصائيات اليوم: حاضرون / غائبون / متأخرون / نسبة الحضور
- **ملخص اليوم:** DatePicker + بحث + فلتر موظفين + فلتر حالة اليوم + نقر مزدوج للتسجيل السريع
- **سجل الحضور:** من/إلى + بحث + فلتر حالة + تعديل/حذف + ترقيم
- **تسجيل سريع جماعي:** حضور / انصراف / غياب مع تحديد متعدد → `BulkPunchAsync`
- **تسجيل فردي:** عبر `AttendanceDialog` — الحساب دائماً عبر `AttendanceCalculator` عند الحفظ
- قيد فريد: موظف واحد + يوم واحد

### 3.5 الإجازات
- أنواع: سنوية / مرضية / طارئة / بدون راتب
- حقول: موظف، نوع، من، إلى، عدد الأيام (مزامن مع التواريخ)، معتمدة، سبب
- فلاتر في الذاكرة بدون ترقيم Backend
- **ملاحظة مهمة:** لا تؤثر الإجازات على الرواتب أو الحضور حالياً — مجرد سجل + اعتماد checkbox
- فجوة صلاحيات: `ManageLeaves` غير مُطبَّق في الواجهة الحالية

### 3.6 الرواتب
- اختيار فترة أسبوعية/شهرية + من/إلى
- معاينة التوزيع → جدول (أساسي، حضور، غياب، خصم تأخير، إضافي، أقساط، صافي)
- توزيع فعلي عبر حوار تحديد موظفين → `PayrollService.DistributeAsync` (Transaction)
- تسديد جزئي/كامل عبر `PaymentDialog`
- عرض آخر ~200 بند توزيع
- الراتب ثابت للفترة (لا يُخفض بالغياب) — يخصم التأخير ويُضاف الإضافي وتُخصم الأقساط المستحقة

### 3.7 القروض والأقساط
- إضافة قرض: مبلغ، نوع تقسيط (أسبوعي/شهري)، عدد أقساط، أول استحقاق، ملاحظات
- التعديل: الملاحظات فقط
- تبويب قروض + تبويب متابعة أقساط مع ترقيم على الأقساط
- تسديد قسط يدوي (أو خصم تلقائي من الرواتب بمصدر `Payroll`)
- حذف قرض يحذف الأقساط والمدفوعات (Cascade جزئي)

### 3.8 النقاط والمكافآت
- سجل نقاط (Ledger) + فلتر سنة/بحث + إضافة يدوية
- مكافآت سنوية: احتساب للجميع / اعتماد / تسديد
- سير العمل: Calculated → Approved → PartiallyPaid / FullyPaid
- سعر النقطة يُلتقط Snapshot عند الاحتساب
- نقطة حضور تلقائية idempotent بمفتاح `ATTEND:{attendanceId}`

### 3.9 التقارير (15 تقريراً)
| المجموعة | المفتاح | المحتوى |
|---|---|---|
| الموظفون | `employees_all` | جميع الموظفين |
| الموظفون | `employees_salaries` | الرواتب الأساسية |
| الموظفون | `employees_payroll` | توزيع الرواتب (حد 500) |
| الحضور | `att_full` | الحضور الكامل (حد 1000) |
| الحضور | `att_absent` | الغيابات |
| الحضور | `att_overtime` | تأخير وإضافي |
| الحضور | `att_late` | خصومات التأخير |
| القروض | `loans_all` | جميع القروض |
| القروض | `loans_unpaid` | غير المسددة |
| القروض | `loans_overdue` | أقساط متأخرة |
| الإجازات | `leaves_all` | جميع الإجازات |
| النقاط | `rewards_annual` | المكافآت السنوية |
| النقاط | `rewards_by_type` | النقاط حسب النوع |
| النقاط | `rewards_ledger` | سجل النقاط |
| النقاط | `rewards_payouts` | صرف المكافآت |

- تصدير Excel فقط عبر ClosedXML
- يتطلب حالياً `ExportReports` حتى لمجرد التحميل (يجب تصحيحه في Web: ViewReports للعرض و ExportReports للتصدير)

### 3.10 الإعدادات
- أوقات الدوام: بداية/نهاية، سماح تأخير، سماح إضافي
- مبالغ افتراضية: خصم تأخير، مكافأة ساعة إضافية، سعر النقطة
- قواعد شرائح خصم التأخير بصيغة نصية `من|إلى|مبلغ`
- تغيير سعر النقطة يكتب سجل في `PointPriceHistories`

### 3.11 المديرون والصلاحيات
- CRUD مديرين
- منع حذف المدير رقم 1
- اسم المستخدم غير قابل للتعديل بعد الإنشاء
- كلمة مرور فارغة عند التعديل = الإبقاء على القديمة
- فجوة: لا يوجد `Require(ManageAdmins)` صريح في بعض عمليات الحذف/الحفظ (يُعتمد على إخفاء الشاشة فقط) — يجب فرضه في API

---

## 4. قاعدة البيانات

### 4.1 الاتصال
```
Server=(localdb)\mssqllocaldb;Database=EmployeeManagmentDB;Trusted_Connection=True;
```
- Hard-coded في `Data/AppDbContext.OnConfiguring`
- ملفات `App_Data/*.mdf|ldf` موجودة لكنها غير مستخدمة مباشرة من الكود (نسخة مرفقة/احتياطية محتملة)

### 4.2 الجداول (18)

| الجدول | الغرض | علاقات أساسية |
|---|---|---|
| Admins | المديرون والصلاحيات | لا FK صادرة |
| Employees | الموظفون | أب لمعظم الجداول |
| Attendances | الحضور اليومي | FK Employee — Unique(EmployeeId, Date) |
| Leaves | الإجازات | FK Employee Cascade |
| Loans | القروض | FK Employee Cascade |
| LoanInstallments | الأقساط | FK Loan Cascade — Unique(LoanId, Sequence) |
| LoanPayments | مدفوعات الأقساط | FK Loan Restrict + Installment Cascade + PayrollItem SetNull |
| PayrollRuns | دورة توزيع راتب | Unique(PeriodType, Start, End) |
| PayrollItems | بند راتب لموظف | FK Run Cascade + Employee Restrict — Unique(Run, Employee) |
| SalaryPayments | تسديد راتب | FK PayrollItem Cascade |
| PointTypeDefinitions | أنواع النقاط | مستقلة |
| PointLedgers | سجل النقاط | FK Employee Cascade — Unique filtered IdempotencyKey |
| PointPriceHistories | تاريخ سعر النقطة | مستقلة |
| AnnualRewardPayouts | صرف مكافأة سنوية | Unique(EmployeeId, Year) |
| RewardPayments | تسديد مكافأة | FK Payout Cascade |
| SystemSettings | إعدادات النظام (صف واحد) | SettingsId = 1 |
| LateDeductionRules | شرائح خصم التأخير | مستقلة |
| AnnualRewards | **Legacy** نقاط قديمة | يُرحَّل إلى PointLedgers |
| AuditLogs | سجل التدقيق | بدون FK |

### 4.3 مخطط العلاقات (مبسّط)

```
Admins (مستقل)
Employees
  ├── Attendances (1:N, unique per day)
  ├── Leaves (1:N)
  ├── Loans (1:N)
  │     ├── LoanInstallments (1:N)
  │     │     └── LoanPayments (1:N)
  │     └── LoanPayments (1:N)
  ├── PayrollItems (1:N, Restrict delete)
  │     ├── SalaryPayments (1:N)
  │     └── LoanPayments (اختياري)
  ├── PointLedgers (1:N)
  ├── AnnualRewardPayouts (1:N per year unique)
  │     └── RewardPayments (1:N)
  └── AnnualRewards (legacy 1:N)

SystemSettings (singleton)
LateDeductionRules
PointTypeDefinitions ← PointLedgers
PointPriceHistories
PayrollRuns ← PayrollItems
AuditLogs
```

### 4.4 التعدادات (Enums)

| Enum | القيم |
|---|---|
| SalaryType | Weekly=0, Monthly=1 |
| AttendanceStatus | Present, Absent, Late, OnLeave |
| LoanStatus | Active, FullyPaid, Cancelled |
| InstallmentStatus | Due, PartiallyPaid, Paid, Overdue |
| LoanPaymentSource | Manual, Payroll |
| LoanType | Weekly=0, Installment=1 (legacy), Monthly=2 |
| LeaveType | Sick, Annual, Emergency, Unpaid |
| PayrollPeriodType | Weekly, Monthly |
| PayrollRunStatus | Draft, Distributed, PartiallyPaid, FullyPaid |
| PointEffect | Add, Subtract |
| PointCategory | Positive, Penalty, Administrative |
| PointSource | AttendanceAuto, Manual, Penalty, Administrative, Legacy |
| RewardPayoutStatus | Calculated, Approved, PartiallyPaid, FullyPaid, Cancelled |
| AppPermission | 27 صلاحية (انظر القسم 6) |
| PointType (legacy) | Attendance, WorkAppreciation, PrayerAndFasting, EthicalBehavior |

### 4.5 البيانات الابتدائية (Seed)
- Admin: `admin` / `admin123` (BCrypt) — كل الصلاحيات مفعّلة
- SystemSettings: دوام 07:00–15:00، سماح تأخير 15، سماح إضافي 40، سعر نقطة 1000
- LateDeductionRules: 4 شرائح (قيم seed صغيرة تُضاعف ×1000 عند الإقلاع إن ≤20)
- PointTypeDefinitions: حضور يومي / تقدير العمل / عقوبة / نقاط إدارية
- PointPriceHistory: سعر ابتدائي 1000

### 4.6 Migrations
1. `20260204171504_InitialCreate`
2. `20261124175656_SystemUpgrade`

---

## 5. طبقة الخدمات ومنطق العمل

| الخدمة | المسؤولية | ملاحظات للترحيل |
|---|---|---|
| AuthService | Login/Logout + CurrentAdmin ثابت | → JWT + Claims + Refresh |
| PermissionService | Has / Require على 27 صلاحية | → سياسات API + فلاتر Frontend |
| AuditService | كتابة AuditLogs (تبتلع الأخطاء) | → Middleware/Decorator |
| SettingsService | إعدادات + قواعد تأخير + تاريخ سعر النقطة | نقل كما هو |
| AttendanceCalculator | حساب تأخير/إضافي/خصم/ساعات (دالة نقية) | **أولوية قصوى للحفاظ على النتائج** |
| AttendanceService | حفظ/حذف/جماعي + نقاط حضور | Transactions |
| PointsService | Ledger + Idempotency + ترحيل Legacy | |
| LoanService | إنشاء أقساط + تسديد + حالات | حساب الباقي مهم |
| PayrollService | معاينة/توزيع/تسديد | Transaction + خصم أقساط |
| RewardService | احتساب/اعتماد/تسديد سنوي | Snapshot للسعر |
| ThemeService | Light/Dark محلي | → تفضيل Frontend فقط |

### 5.1 قواعد عمل حرجة يجب عدم تغيير نتائجها

#### الحضور (`AttendanceCalculator`)
- غياب أو بلا دخول → Status=Absent وكل المبالغ/الساعات = 0
- دقائق التأخير = max(0, دقائق بعد البداية − LateGraceMinutes)
- خصم التأخير = أول قاعدة نشطة تطابق الشريحة، وإلا fallback لخصم الموظف
- الإضافي يبدأ فقط بعد (نهاية الدوام + OvertimeGraceMinutes)
- الكتلة الأولى تُدفع عند تجاوز السماح؛ كل ساعة كاملة إضافية = كتلة
- Status = Late إن LateMinutes > 0 وإلا Present
- الحفظ يعيد الحساب دائماً (حتى لو عُدّلت القيم يدوياً في الحوار)

#### الرواتب (`PayrollService`)
- يشمل فقط الموظفين النشطين من نفس نوع الفترة (أسبوعي/شهري)
- PresentDays / AbsentDays من سجلات الحضور
- Gross = Salary + Overtime − Late
- خصم الأقساط من الأقدم، بحد أقصى max(0, Gross)
- Net = max(0, Gross − LoanDeductions)
- **الراتب لا يُخفض بالغياب**
- الإجازات لا تدخل في الحساب
- OtherDeductions / OtherAdditions موجودان لكن دائماً 0 حالياً
- رفض توزيع مكرر لنفس (Type, Start, End)

#### القروض
- InstallmentAmount = Round(Amount/Count, 2) والأخير يأخذ الباقي
- أسبوعي: +7 أيام — شهري: +1 شهر
- لا سماح بتجاوز المتبقي عند التسديد

#### المكافآت
- الرصيد = max(0, مجموع SignedPoints للسنة)
- المبلغ = الرصيد × PointPrice الحالي (يُلتقط Snapshot)
- التسديد فقط بعد الاعتماد
- إعادة الاحتساب ممنوعة بعد أي دفعة

---

## 6. الصلاحيات (نقل كامل مطلوب)

### 6.1 صلاحيات الشاشات (9)
CanAccessEmployees, CanAccessAttendance, CanAccessLoans, CanAccessLeaves, CanAccessRewards, CanAccessReports, CanAccessPayroll, CanAccessSettings, CanManageAdmins

### 6.2 صلاحيات العمليات (18)
CanAddEmployee, CanEditEmployee, CanDeleteEmployee, CanRecordAttendance, CanEditAttendance, CanDeleteAttendance, CanAddLoan, CanPayInstallment, CanDistributePayroll, CanPaySalary, CanAddPoints, CanDeductPoints, CanApproveRewards, CanPayRewards, CanExportReports, CanRecalculateRewards, CanManageLeaves (+ الشاشات أعلاه)

### 6.3 مصفوفة AppPermission
كل صلاحية عملية تتطلب **علم الشاشة + علم العملية**.

| Permission | الشرط |
|---|---|
| ViewEmployees | CanAccessEmployees |
| Add/Edit/DeleteEmployee | AccessEmployees + العلم المقابل |
| ViewAttendance | CanAccessAttendance |
| Record/Edit/DeleteAttendance | AccessAttendance + العلم |
| ViewLoans | CanAccessLoans |
| AddLoan / PayInstallment | AccessLoans + العلم |
| ViewLeaves | CanAccessLeaves |
| ManageLeaves | AccessLeaves + CanManageLeaves |
| ViewPayroll | CanAccessPayroll |
| DistributePayroll / PaySalary | AccessPayroll + العلم |
| ViewPoints / ViewRewards | CanAccessRewards |
| Add/DeductPoints, Approve/Pay/RecalculateRewards | AccessRewards + العلم |
| ViewReports | CanAccessReports |
| ExportReports | AccessReports + CanExportReports |
| ManageSettings | CanAccessSettings |
| ManageAdmins | CanManageAdmins |

### 6.4 فجوات يجب إغلاقها في Web
- فرض `ManageLeaves` على CRUD الإجازات
- فرض صلاحيات حذف/تعديل القروض
- فرض `ManageAdmins` على كل عمليات المديرين داخل API
- فصل ViewReports عن ExportReports في التحميل
- إخفاء الأزرار في Frontend **بالإضافة إلى** التحقق في API (ليس بدلاً منه)

---

## 7. التقارير والطباعة والتصدير

| الميزة | الحالة الحالية | المطلوب في Web |
|---|---|---|
| معاينة شبكة | موجودة | جداول حديثة + معاينة طباعة |
| Excel | ClosedXML | الإبقاء على نفس البيانات/الأعمدة |
| PDF | غير موجود (مؤجّل في DELIVERY_REPORT) | إضافة مع RTL |
| طباعة A4/A5 | غير موجودة | إضافة Portrait/Landscape |
| كشف حساب | مذكور في بعض الوثائق وغير منفّذ | لا يُخترع كوظيفة قديمة — يمكن كتحسين لاحق موثّق |

**قاعدة:** عدم تغيير نتائج التقارير أو الحسابات المستخرجة من المنطق الحالي.

---

## 8. التقنيات المستهدفة للتحويل

### Backend
- ASP.NET Core **10** (متوافق مع مشروع WPF الحالي على net10)
- Clean Architecture:
  ```
  /backend
    /API
    /Application
    /Domain
    /Infrastructure
  ```
- EF Core 10 لـ CRUD والعلاقات
- Dapper للاستعلامات الثقيلة (التقارير / لوحة التحكم / قوائم مرقّمة معقّدة)
- JWT Authentication + Authorization Policies لكل AppPermission
- Validation (FluentValidation أو DataAnnotations) + Exception Middleware
- Serilog / ILogger للتسجيل
- Transactions للعمليات الحساسة (توزيع رواتب، تسديد، bulk punch)

### Frontend
```
/frontend
  /src
    /components
    /pages
    /layouts
    /services
    /hooks
    /models
    /utils
    /assets
```
- React 19 + TypeScript + Vite
- Tailwind CSS
- مكتبة UI خفيفة ومتناسقة (يُفضّل shadcn/ui أو مشابه — بدون مكتبات ثقيلة)
- TanStack Query + React Router
- RTL + العربية من الأساس
- Dark/Light Mode
- Lazy routes + Skeleton + Toast

### التوثيق
```
/docs
  MIGRATION_ANALYSIS.md   ← هذا الملف
  MIGRATION_PROGRESS.md
  API_DOCUMENTATION.md
```

### قاعدة البيانات المركزية
- الإبقاء على SQL Server (أو SQL Server على الخادم) بنفس المخطط قدر الإمكان
- آلية ترحيل آمنة من LocalDB → DB المركزية (نسخ جداول + تحقق من العدادات + منع التكرار عبر المفاتيح)
- Frontend **ممنوع** من الاتصال المباشر بقاعدة البيانات

---

## 9. خطة المراحل (تنفيذ متسلسل)

| المرحلة | المحتوى | معيار الإنجاز |
|---|---|---|
| **0 — تحليل** | هذا المستند | خريطة كاملة بدون حذف شيء |
| **1 — Scaffold** | هيكل backend/frontend/docs + Auth JWT أساسي | تشغيل API + Login |
| **2 — Domain & DB** | نقل Entities + EF + ربط DB المركزية/LocalDB مؤقتاً | Migrate ناجح + قراءة جداول |
| **3 — الموظفون + Dashboard** | APIs + صفحات + صلاحيات | CRUD مطابق |
| **4 — الحضور** | Calculator + Bulk + فردي | نتائج حساب مطابقة لـ WPF |
| **5 — الإجازات + الإعدادات** | CRUD + قواعد التأخير | مطابق |
| **6 — القروض** | إنشاء/تسديد/حالات | مطابق مالياً |
| **7 — الرواتب** | معاينة/توزيع/تسديد | Transaction + نتائج مطابقة |
| **8 — النقاط والمكافآت** | Ledger + Payouts | مطابق |
| **9 — التقارير** | 15 تقريراً + Excel (+ PDF جديد) | بيانات مطابقة |
| **10 — المديرون والصلاحيات** | إدارة كاملة على API+UI | فرض صارم |
| **11 — ترحيل البيانات** | أداة ترحيل LocalDB → مركزي | بدون فقدان/تكرار |
| **12 — اختبار تكافؤ** | مقارنة وظائف ونتائج | تقرير تسليم |
| **13 — إخراج WPF من الإنتاج** | نسخة احتياطية ثم إزالة من حل الإنتاج | فقط بعد نجاح 12 |

---

## 10. قائمة وظائف يجب نقلها (Checklist)

### مصادقة وأمان
- [ ] تسجيل الدخول
- [ ] تسجيل الخروج
- [ ] حماية كلمات المرور (BCrypt)
- [ ] JWT + صلاحيات على كل endpoint
- [ ] Audit log للعمليات الحساسة

### لوحة التحكم
- [ ] 8 بطاقات إحصاء
- [ ] 4 رسوم بيانية
- [ ] 4 قوائم نشاط أخير
- [ ] تنقل من البطاقات

### الموظفون
- [ ] قائمة + بحث + فلترة + ترقيم
- [ ] إحصائيات البطاقات
- [ ] إضافة / تعديل / حذف
- [ ] صلاحيات العمليات

### الحضور
- [ ] ملخص اليوم + فلاتر
- [ ] سجل + ترقيم
- [ ] تسجيل فردي
- [ ] تسجيل جماعي (حضور/انصراف/غياب)
- [ ] تعديل / حذف
- [ ] حساب التأخير والإضافي مطابق

### الإجازات
- [ ] قائمة + فلاتر
- [ ] إضافة / تعديل / حذف
- [ ] اعتماد
- [ ] فرض ManageLeaves

### الرواتب
- [ ] معاينة فترة
- [ ] توزيع مع اختيار موظفين
- [ ] قائمة بنود
- [ ] تسديد جزئي/كامل
- [ ] خصم أقساط تلقائي عند التوزيع

### القروض
- [ ] إضافة مع توليد أقساط
- [ ] تعديل ملاحظات
- [ ] حذف
- [ ] متابعة أقساط + ترقيم
- [ ] تسديد قسط

### النقاط والمكافآت
- [ ] سجل نقاط + إضافة يدوية
- [ ] نقطة حضور تلقائية
- [ ] احتساب سنوي (فردي/للجميع)
- [ ] اعتماد
- [ ] تسديد
- [ ] إعادة احتساب بشروطها

### التقارير
- [ ] 15 تقريراً
- [ ] فلاتر بحث/تاريخ/سنة/حالة
- [ ] تصدير Excel
- [ ] معاينة طباعة + PDF (جديد مع المحافظة على النتائج)

### الإعدادات
- [ ] أوقات الدوام والمبالغ
- [ ] شرائح خصم التأخير
- [ ] سعر النقطة + تاريخه

### المديرون
- [ ] قائمة
- [ ] إضافة / تعديل / حذف
- [ ] 9+18 علم صلاحيات
- [ ] منع حذف AdminId=1

### النظام
- [ ] Dark/Light
- [ ] RTL عربي
- [ ] Responsive
- [ ] Lazy loading
- [ ] ترحيل بيانات آمن

---

## 11. قرارات تقنية مُثبتة من التحليل

1. **لا نبدأ نظاماً من الصفر** — ننقل المنطق من Services الحالية حرفياً حيث أمكن (`AttendanceCalculator`, `PayrollService`, …).
2. **لا توجد أقسام/إدارات** في الكود — لن تُخترع كوظيفة قديمة.
3. **PDF/طباعة** تحسين جديد فوق التقارير الحالية دون تغيير الحسابات.
4. **LocalDB يبقى مصدر الحقيقة** إلى حين اكتمال الترحيل والتحقق.
5. **مشروع WPF لا يُحذف** قبل اكتمال مرحلة الاختبار المقارن ونسخة احتياطية.
6. **Node.js غير مثبت حالياً على الجهاز** — مطلوب تثبيته قبل بناء Frontend (Vite/React).
7. **.NET SDK 10 متوفر** — مناسب لـ ASP.NET Core 10.

---

## 12. مخاطر معروفة

| المخاطر | التأثير | المعالجة |
|---|---|---|
| منطق موزع بين Services و Code-Behind | فقدان وظائف عند النقل | جرد الشاشات أعلاه + اختبار تكافؤ |
| تضخيم مبالغ ≤20 عند كل إقلاع WPF | تشويه بيانات | عدم نقل سلوك fix-up الأعمى؛ ترحيل القيم النهائية كما هي |
| صلاحيات ناقصة في بعض الشاشات | ثغرات | فرض كامل في API |
| حذف موظف مع PayrollItems (Restrict) | أخطاء حذف | نفس السلوك + رسالة واضحة |
| عدم Unique على Username في DB | تكرار محتمل | إضافة قيد فريد في الترحيل |
| جلسات WPF بلا انتهاء | سلوك مختلف في Web | JWT مع انتهاء + Refresh موثّق |

---

## 13. الخطوة التالية

الانتقال إلى **المرحلة 1 — Scaffold**:
1. إنشاء حلول `backend` (API / Application / Domain / Infrastructure)
2. إعداد هيكل `frontend` (بعد تثبيت Node.js)
3. توثيق التقدم في `MIGRATION_PROGRESS.md`
4. عدم حذف أي ملف من مشروع WPF الحالي

---

*هذا المستند هو المرجع الأساسي لكل مراحل التحويل. أي تغيير في منطق العمل يجب أن يُوثَّق هنا أولاً.*
