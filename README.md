# برنامج حامد — نظام إدارة الموظفين (Web)

نظام ويب متكامل لإدارة الموظفين والحضور والرواتب والقروض والمكافآت، مبني على:

- **Backend:** ASP.NET Core 10 Web API
- **Frontend:** React 19 + TypeScript + Vite + Tailwind CSS
- **Database:** SQL Server (`EmployeeManagmentDB`)

> تم استبدال تطبيق WPF Offline بهذا النظام. توجد نسخة احتياطية من WPF داخل مجلد `backups/`.

---

## هيكل المشروع

```
EmployeeManagment/
├── backend/                 # ASP.NET Core Clean Architecture
│   ├── EmployeeManagment.API
│   ├── EmployeeManagment.Application
│   ├── EmployeeManagment.Domain
│   └── EmployeeManagment.Infrastructure
├── frontend/                # React SPA
├── docs/                    # توثيق الترحيل والـ API
├── backups/                 # نسخة احتياطية من نظام WPF القديم
└── README.md
```

---

## التشغيل المحلي

### 1) Backend (API)

```bash
cd backend/EmployeeManagment.API
dotnet run --launch-profile http
```

العنوان الافتراضي: `http://localhost:5263`  
Swagger: `http://localhost:5263/swagger`

### 2) Frontend

```bash
cd frontend
npm install
npm run dev
```

العنوان: `http://localhost:5173`

### بيانات الدخول الافتراضية

- المستخدم: `admin`
- كلمة المرور: `admin123`

---

## البناء للإنتاج

```bash
# API
cd backend/EmployeeManagment.API
dotnet publish -c Release -o ./publish

# Frontend
cd frontend
npm run build
# الناتج في frontend/dist
```

قبل النشر عدّل في إعدادات الإنتاج:

- `ConnectionStrings:DefaultConnection`
- `Jwt:Key` (مفتاح قوي جديد)
- `Cors:Origins` (دومين الموقع الحقيقي)

---

## التوثيق

| الملف | المحتوى |
|---|---|
| `docs/MIGRATION_ANALYSIS.md` | تحليل نظام WPF السابق |
| `docs/MIGRATION_PROGRESS.md` | تقدم التحويل |
| `docs/API_DOCUMENTATION.md` | مرجع واجهات الـ API |

---

## الوحدات

لوحة التحكم · الموظفون · الحضور · الإجازات · الرواتب · القروض · النقاط والمكافآت · التقارير · الإعدادات · المديرين والصلاحيات
