# سامانه استعلام تخلفات رانندگی

پروژهٔ درس پایگاه داده با **ASP.NET Core Razor Pages، .NET 10، ADO.NET و SQL Server**. سامانه امکان ثبت و ویرایش افراد، خودروها و تخلفات و استعلام سوابق با کد ملی، بازهٔ تاریخ یا شمارهٔ پلاک را فراهم می‌کند.

| مسیر | محتوا |
| --- | --- |
| [`TrafficViolation.Web/`](TrafficViolation.Web/) | کد وب‌سایت اصلی و دستورهای پارامتری SQL در Repositoryها (SQL Server) |
| [`TrafficViolation.Supabase/`](TrafficViolation.Supabase/) | نسخهٔ دوم و نمایشی سایت با Npgsql و Supabase (PostgreSQL) — نسخهٔ اصلی نیست |
| [`supabase/`](supabase/) | اسکریپت‌ها و پرس‌وجوهای PostgreSQL برای پایگاه دادهٔ دوم روی Supabase |
| [`database/Scripts/`](database/Scripts/) | ساخت پایگاه، جدول‌ها، محدودیت‌ها و داده‌های نمونه |
| [`database/Queries/`](database/Queries/) | یک فایل SQL برای هر یک از پنج خواستهٔ پروژه |
| [`docs/`](docs/) | مستندات طراحی پایگاه داده |
| [`phase5-screenshots/`](phase5-screenshots/) | تصاویر واقعی رابط کاربری |
| [`گزارش نهایی پروژه.pdf`](<گزارش نهایی پروژه.pdf>) | گزارش نهایی پروژه (PDF) شامل طراحی پایگاه داده، نمودار ERD، نرمال‌سازی، شواهد آزمون و پیوست‌ها |
| [`TrafficViolation-Final-Report.docx`](TrafficViolation-Final-Report.docx) | منبع Word گزارش نهایی و شواهد آزمون |

## اجرای محلی

به ‎.NET 10 SDK و SQL Server نیاز است. برای راه‌اندازی روی یک SQL Server تازه، با SSMS فایل‌های `database/Scripts/` را از `01` تا `04` به‌ترتیب اجرا کنید. اگر `TrafficViolationDB` از قبل ایجاد شده است، لازم نیست اسکریپت‌های راه‌اندازی و داده‌های نمونه را دوباره اجرا کنید.

از ریشهٔ مخزن، نام سرور را مطابق محیط خود تنظیم کنید. `localhost` در این نمونه برای یک نمونهٔ پیش‌فرض محلی است؛ برای SQL Server Express ممکن است `localhost\SQLEXPRESS` لازم باشد. حساب ویندوز اجراکنندهٔ برنامه باید به پایگاه دسترسی داشته باشد.

```powershell
$env:Database__ConnectionString = 'Server=localhost;Database=TrafficViolationDB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;'
dotnet run --project .\TrafficViolation.Web\TrafficViolation.Web.csproj --launch-profile http
```

سپس [http://localhost:5067](http://localhost:5067) را باز کنید. رشتهٔ اتصال بالا نمونهٔ محیط محلی است و `TrustServerCertificate=True` برای همان محیط توسعه در نظر گرفته شده است.

فایل‌های `01_InsertOperations.sql` و `02_UpdateOperations.sql` در `database/Queries/` نمونهٔ عملیات نوشتن هستند و برای مشاهدهٔ داده‌ها لازم نیست اجرا شوند. سه فایل بعدی، نمونه‌های استعلام خواندنی‌اند.

## استقرار در Vercel

این پروژه با `Dockerfile` ریشه و پیش‌تنظیم [Container Runtime](https://vercel.com/docs/functions/runtimes/container) روی پورت ۸۰ اجرا می‌شود. در Vercel، ریشهٔ پروژه را همان ریشهٔ مخزن قرار دهید و `Database__ConnectionString` را در Environment Variables با رشتهٔ اتصال یک SQL Server میزبانی‌شده تنظیم کنید. اتصال Windows Authentication به SQL Server روی کامپیوتر محلی از Vercel قابل استفاده نیست.

برای نمایش عمومی، از پایگاه جداگانه با داده‌های نمونه استفاده کنید: صفحه‌های مدیریتی این پروژه ورود کاربری ندارند. برای ساخت پایگاه نمونه، چهار اسکریپت `database/Scripts/` را روی یک SQL Server آزمایشی تازه اجرا کنید و اطلاعات اتصال را در مخزن ذخیره نکنید.

## نسخهٔ دوم نمایشی با Supabase

نسخهٔ دوم و نمایشی سایت در [`TrafficViolation.Supabase/`](TrafficViolation.Supabase/) قرار دارد و **نسخهٔ اصلی نیست**. این نسخه همان امکانات را دارد، اما به‌جای SQL Server با **Npgsql** به پایگاه آنلاین **Supabase / PostgreSQL** در اسکیمای `traffic` وصل می‌شود. کد و پایگاه اصلی پروژه تغییری نکرده‌اند.

برای اجرای محلی نسخهٔ دوم، `Database__ConnectionString` را با رشتهٔ اتصال Supabase تنظیم کنید و سپس (پورت `5068`):

```powershell
dotnet run --project .\TrafficViolation.Supabase\TrafficViolation.Supabase.csproj --launch-profile http
```

راهنمای کامل اتصال و استقرار جداگانه روی Vercel در [`TrafficViolation.Supabase/README.md`](TrafficViolation.Supabase/README.md) و [`supabase/README.md`](supabase/README.md) آمده است. نسخهٔ نمایشی اکنون روی Vercel در نشانی <https://traffic-violation-supabase.vercel.app> در دسترس است؛ پروژهٔ Vercel با Root Directory برابر `TrafficViolation.Supabase` و متغیر `Database__ConnectionString` در Environment Variables تنظیم شده است. رمز پایگاه داده را در مخزن یا فایل‌های عمومی قرار ندهید.
