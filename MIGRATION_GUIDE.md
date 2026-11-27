# Migration Commands

## إنشاء Migration جديد
```powershell
Add-Migration InitialCreate
```

## تطبيق Migration على قاعدة البيانات
```powershell
Update-Database
```

## إعادة Migration إلى نقطة معينة
```powershell
Update-Database -Migration MigrationName
```

## حذف آخر Migration
```powershell
Remove-Migration
```

## عرض جميع Migrations
```powershell
Get-Migration
```

## إنشاء SQL Script من Migration
```powershell
Script-Migration
```

## ملاحظات مهمة
- تأكد من أن سلسلة الاتصال صحيحة في `AppDbContext.cs`
- يتم إنشاء قاعدة البيانات تلقائياً عند تشغيل `Update-Database`
- سيتم إنشاء مستخدم admin افتراضي بكلمة مرور: admin123
