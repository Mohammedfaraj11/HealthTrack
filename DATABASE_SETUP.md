# إعداد قاعدة البيانات - HealthTrack System

## 🗄️ تكوين SQL Server 2021

تم تحديث النظام لاستخدام SQL Server 2021 بدلاً من LocalDB.

### 📋 متطلبات النظام

1. **SQL Server 2021** (أو أحدث)
2. **SQL Server Management Studio (SSMS)** (اختياري)
3. **.NET 9.0 SDK**

### ⚙️ إعدادات الاتصال

#### 1. إعدادات التطوير (Development)
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=HealthTrackDb;Integrated Security=true;TrustServerCertificate=true;MultipleActiveResultSets=true"
  }
}
```

#### 2. إعدادات الإنتاج (Production)
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER_NAME;Database=HealthTrackDb;User Id=YOUR_USERNAME;Password=YOUR_PASSWORD;TrustServerCertificate=true;MultipleActiveResultSets=true"
  }
}
```

### 🔧 خيارات التكوين المختلفة

#### أ) Windows Authentication (الافتراضي)
```
Server=localhost;Database=HealthTrackDb;Integrated Security=true;TrustServerCertificate=true;MultipleActiveResultSets=true
```

#### ب) SQL Server Authentication
```
Server=localhost;Database=HealthTrackDb;User Id=sa;Password=YourPassword123!;TrustServerCertificate=true;MultipleActiveResultSets=true
```

#### ج) خادم بعيد (Remote Server)
```
Server=192.168.1.100,1433;Database=HealthTrackDb;User Id=healthtrack_user;Password=SecurePassword123!;TrustServerCertificate=true;MultipleActiveResultSets=true
```

#### د) Named Instance
```
Server=localhost\SQLEXPRESS;Database=HealthTrackDb;Integrated Security=true;TrustServerCertificate=true;MultipleActiveResultSets=true
```

### 🚀 خطوات الإعداد

#### 1. تأكد من تشغيل SQL Server
```bash
# تحقق من حالة الخدمة
services.msc
# أو استخدم PowerShell
Get-Service -Name "MSSQLSERVER"
```

#### 2. إنشاء قاعدة البيانات
```bash
# في مجلد المشروع
dotnet ef database update
```

#### 3. التحقق من الاتصال
```bash
# اختبار الاتصال
dotnet ef database drop --dry-run
```

### 📊 هيكل قاعدة البيانات

#### الجداول الرئيسية:
- **AspNetUsers** - بيانات المستخدمين
- **AspNetRoles** - الأدوار والصلاحيات
- **MedicalRecords** - السجلات الطبية
- **MedicalVisits** - الزيارات الطبية
- **InsuranceInfos** - معلومات التأمين
- **Notifications** - الإشعارات

### 🔐 الأمان والصلاحيات

#### إنشاء مستخدم مخصص لقاعدة البيانات:
```sql
-- إنشاء Login
CREATE LOGIN healthtrack_user WITH PASSWORD = 'SecurePassword123!';

-- إنشاء User في قاعدة البيانات
USE HealthTrackDb;
CREATE USER healthtrack_user FOR LOGIN healthtrack_user;

-- منح الصلاحيات
ALTER ROLE db_datareader ADD MEMBER healthtrack_user;
ALTER ROLE db_datawriter ADD MEMBER healthtrack_user;
ALTER ROLE db_ddladmin ADD MEMBER healthtrack_user;
```

### 🛠️ استكشاف الأخطاء

#### مشكلة الاتصال:
```
SqlException: A network-related or instance-specific error occurred
```
**الحل:**
1. تأكد من تشغيل SQL Server
2. تحقق من اسم الخادم والمنفذ
3. تأكد من تفعيل TCP/IP في SQL Server Configuration Manager

#### مشكلة المصادقة:
```
SqlException: Login failed for user
```
**الحل:**
1. تحقق من بيانات المستخدم وكلمة المرور
2. تأكد من تفعيل SQL Server Authentication
3. تحقق من صلاحيات المستخدم

#### مشكلة الشهادة:
```
SqlException: The certificate chain was issued by an authority that is not trusted
```
**الحل:**
أضف `TrustServerCertificate=true` إلى connection string

### 📝 ملاحظات مهمة

1. **النسخ الاحتياطي**: قم بعمل نسخة احتياطية دورية من قاعدة البيانات
2. **الأداء**: استخدم Connection Pooling للحصول على أفضل أداء
3. **الأمان**: لا تضع كلمات المرور في ملفات التكوين في الإنتاج
4. **المراقبة**: راقب أداء قاعدة البيانات والاستعلامات

### 🔄 الترحيل من LocalDB

إذا كنت تستخدم LocalDB سابقاً:

1. **تصدير البيانات** (إذا وجدت):
```bash
dotnet ef script-migration --output migration.sql
```

2. **تحديث Connection String** في appsettings.json

3. **تطبيق Migrations**:
```bash
dotnet ef database update
```

### 📞 الدعم الفني

في حالة مواجهة مشاكل:
1. تحقق من logs التطبيق
2. راجع SQL Server Error Log
3. استخدم SQL Server Profiler لمراقبة الاستعلامات

---

**تم التحديث:** تم تحديث النظام بنجاح لاستخدام SQL Server 2021 ✅
