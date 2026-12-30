# نسخهٔ دوم نمایشی — سایت با Supabase (PostgreSQL)

این پوشه **نسخهٔ دوم و نمایشی** سایت است؛ **نسخهٔ اصلی پروژه نیست**. نسخهٔ اصلی در [`../TrafficViolation.Web/`](../TrafficViolation.Web/) قرار دارد و با **SQL Server** و `Microsoft.Data.SqlClient` کار می‌کند و در این نسخه دست‌نخورده مانده است.

این نسخه برای نمایش عمومی سایت با پایگاه دادهٔ آنلاین **Supabase / PostgreSQL** ساخته شده است. صفحات، فرم‌ها، اعتبارسنجی‌ها و پیام‌ها همان نسخهٔ اصلی‌اند؛ فقط لایهٔ اتصال و دستورهای SQL با **Npgsql 10** و اسکیمای `traffic` در Supabase بازنویسی شده‌اند. در رابط کاربری هم یک نوار زرد «نسخهٔ دوم — نمایشی» اضافه شده تا با نسخهٔ اصلی اشتباه نشود.

## نمایش آنلاین

نسخهٔ نمایشی روی Vercel مستقر شده و از این نشانی در دسترس است: <https://traffic-violation-supabase.vercel.app>

پروژهٔ Vercel با نام `traffic-violation-supabase` ساخته شده، Framework آن روی `container` و Root Directory آن روی `TrafficViolation.Supabase` تنظیم شده و متغیر `Database__ConnectionString` در Environment Variables قرار دارد.

## پیش‌نیازها

- ‎.NET 10 SDK
- پروژهٔ Supabase با نام `TrafficViolation` و اسکیمای `traffic` که با دو فایل [`../supabase/Scripts/01_CreateSchema.sql`](../supabase/Scripts/01_CreateSchema.sql) و [`../supabase/Scripts/02_InsertTestData.sql`](../supabase/Scripts/02_InsertTestData.sql) ساخته و پر شده است.
- دسترسی مستقیم به PostgreSQL از طریق **Transaction Pooler** سوپابیس روی پورت `6543`. Data API پروژه غیرفعال است و نقش‌های `anon` و `authenticated` به اسکیمای `traffic` دسترسی ندارند.

## اجرای محلی

از ریشهٔ مخزن، رشتهٔ اتصال را در متغیر محیطی `Database__ConnectionString` قرار دهید. رمز واقعی را در مخزن ذخیره نکنید؛ نمونهٔ قالب:

```powershell
$env:Database__ConnectionString = 'Host=aws-0-eu-central-1.pooler.supabase.com;Port=6543;Database=postgres;Username=postgres.<project-ref>;Password=<db-password>;SSL Mode=Require;Trust Server Certificate=true;No Reset On Close=true;Max Auto Prepare=0'
dotnet run --project .\TrafficViolation.Supabase\TrafficViolation.Supabase.csproj --launch-profile http
```

سپس [http://localhost:5068](http://localhost:5068) را باز کنید. پورت نسخهٔ دوم `5068` است تا بتوان آن را در کنار نسخهٔ اصلی روی `5067` اجرا کرد.

نکته‌های اتصال:

- برنامه خودش گزینه‌های `No Reset On Close=true` و `Max Auto Prepare=0` را برای سازگاری با Transaction Pooler اعمال می‌کند؛ حتی اگر در رشتهٔ اتصال نوشته نشده باشند.
- در این محیط `SSL Mode=Require;Trust Server Certificate=true` کار می‌کند. اگر گواهی ریشهٔ Supabase را در سیستم‌عامل نصب کرده باشید، می‌توانید از `SSL Mode=VerifyFull` استفاده کنید.
- فایل `appsettings.Development.json` عمداً در این پوشه قرار ندارد تا هیچ رمز یا رشتهٔ اتصال محلی داخل مخزن ذخیره نشود.

## استقرار در Vercel (پروژهٔ جداگانه)

این پوشه `Dockerfile` و `.dockerignore` مستقل خود را دارد و روی پورت `80` اجرا می‌شود. پروژهٔ Vercel با نام `traffic-violation-supabase` ساخته شده، Framework آن روی `container` و **Root Directory** آن روی `TrafficViolation.Supabase` تنظیم شده و متغیر `Database__ConnectionString` در Environment Variables آن قرار دارد. استقرار فعلی با Vercel CLI از پوشهٔ `TrafficViolation.Supabase` انجام شده است. برای استقرار خودکار با هر push، مخزن GitHub را در تنظیمات Git همان پروژهٔ Vercel وصل کنید.

این پروژه کاملاً از پروژهٔ اصلی (ریشهٔ مخزن با SQL Server) جداست. برای نمایش عمومی فقط از داده‌های نمونه استفاده کنید و توجه داشته باشید صفحه‌های مدیریتی ورود کاربری ندارند؛ رمز پایگاه داده را در GitHub، کد کلاینت یا فایل‌های عمومی قرار ندهید.

## ساختار و تفاوت‌های کد

| مسیر | توضیح |
| --- | --- |
| `TrafficViolation.Supabase.csproj` | پروژهٔ وب .NET 10 با بستهٔ `Npgsql` 10.0.0 |
| `Infrastructure/Data/DatabaseConnectionService.cs` | اتصال به PostgreSQL، تست اتصال با `current_database()` و `server_version` و اعمال تنظیمات Transaction Pooler |
| `Infrastructure/Data/*Repository.cs` | دستورهای پارامتری PostgreSQL روی `traffic."Person"`، `traffic."Car"` و `traffic."Violation"` |
| `Infrastructure/Data/DatabaseErrorHelper.cs` | تبدیل خطاهای PostgreSQL مانند `23505`، `23503`، `23502`، `22001`، `22003` و `23514` به پیام‌های فارسی |
| `Pages/` | همان صفحات و اعتبارسنجی نسخهٔ اصلی، فقط با نام‌فضای `TrafficViolation.Supabase` و نشان «نسخهٔ دوم — نمایشی» |
| `Dockerfile` و `.dockerignore` | ساخت و اجرای نسخهٔ دوم به‌صورت کانتینر برای Vercel |

تفاوت‌های داده‌ای اصلی:

- جدول‌ها در اسکیمای `traffic` هستند و نام جدول‌ها و ستون‌ها با حروف بزرگ و داخل گیومه نوشته می‌شوند: `traffic."Person"`، `traffic."Car"`، `traffic."Violation"`.
- نوع‌ها مطابق نسخهٔ اصلی انتخاب شده‌اند: `varchar(10)` برای کد ملی، `timestamp(3)` بدون منطقهٔ زمانی برای زمان تخلف، `numeric(12,2)` برای جریمه، `bytea` برای تصویر و `smallint` برای سال ساخت.
- خروجی `COUNT(*)` با `::integer` به عدد صحیح ۳۲بیتی تبدیل می‌شود تا مدل‌های برنامه مثل نسخهٔ SQL Server مقدار را بخوانند.
- شرط بازهٔ تاریخ همان `>=` برای شروع و `<` برای روز بعد از پایان است.
- در تمام درخواست‌ها از پرس‌وجوهای پارامتری Npgsql استفاده می‌شود؛ ورودی کاربر داخل متن SQL قرار نمی‌گیرد.

## بررسی انجام‌شده

نسخهٔ دوم روی پایگاه واقعی Supabase اجرا و آزمایش شد: نمایش اتصال، جست‌وجوی فرد و تصویر، جست‌وجوی خودرو، سه نوع استعلام، ثبت و ویرایش فرد/خودرو/تخلف، پیام‌های کلید تکراری و اعتبارسنجی فرم‌ها. داده‌های آزمایشی پس از بررسی حذف شدند و پایگاه به حالت نمونهٔ ۴ فرد، ۴ خودرو و ۶ تخلف برگشت.
