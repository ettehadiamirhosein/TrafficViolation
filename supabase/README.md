# نسخهٔ Supabase (PostgreSQL)

این پوشه پایگاه دادهٔ دوم پروژه روی **Supabase / PostgreSQL** را نگه می‌دارد. نسخهٔ اصلی پروژه (ASP.NET Core با `Microsoft.Data.SqlClient` و SQL Server) و فایل‌های `database/` بدون تغییر باقی مانده‌اند.

پروژهٔ Supabase با نام `TrafficViolation` در منطقهٔ `eu-central-1` (فرانکفورت) ساخته شده، اسکیمای `traffic` در آن اجرا شده و داده‌های نمونه درج و بررسی شده‌اند. رمز پایگاه و رشتهٔ اتصال در مخزن ذخیره نمی‌شوند.

## ساختار پوشه

| مسیر | توضیح |
| --- | --- |
| [`Scripts/01_CreateSchema.sql`](Scripts/01_CreateSchema.sql) | ساخت اسکیمای `traffic`، سه جدول، کلیدها، محدودیت‌ها و دو ایندکس کمکی |
| [`Scripts/02_InsertTestData.sql`](Scripts/02_InsertTestData.sql) | درج داده‌های نمونه: ۴ فرد، ۴ خودرو و ۶ تخلف |
| [`Queries/01_InsertOperations.sql`](Queries/01_InsertOperations.sql) | خواستهٔ ۱ — نمونهٔ ثبت فرد، خودرو و تخلف |
| [`Queries/02_UpdateOperations.sql`](Queries/02_UpdateOperations.sql) | خواستهٔ ۲ — نمونهٔ ویرایش با کلید اصلی |
| [`Queries/03_PersonVehicleInquiry.sql`](Queries/03_PersonVehicleInquiry.sql) | خواستهٔ ۳ — استعلام با کد ملی |
| [`Queries/04_PersonDateRangeInquiry.sql`](Queries/04_PersonDateRangeInquiry.sql) | خواستهٔ ۴ — استعلام با کد ملی و بازهٔ تاریخ |
| [`Queries/05_VehicleInquiry.sql`](Queries/05_VehicleInquiry.sql) | خواستهٔ ۵ — استعلام با شمارهٔ پلاک |

## اجرای اسکریپت‌ها

برای ساخت دوبارهٔ پایگاه روی یک پروژهٔ خالی Supabase، در **SQL Editor** ابتدا `Scripts/01_CreateSchema.sql` و سپس `Scripts/02_InsertTestData.sql` را اجرا کنید. هر دو فایل داخل تراکنش‌اند و در صورت خطا تغییراتشان برمی‌گردد.

فایل‌های `Queries/01_InsertOperations.sql` و `Queries/02_UpdateOperations.sql` نمونهٔ دستی نوشتن داده‌اند؛ اجرایشان داده اضافه یا ویرایش می‌کند و برای مشاهدهٔ داده‌ها لازم نیست اجرا شوند. سه فایل بعدی فقط خواندنی‌اند و برای نمایش نتیجهٔ استعلام‌ها در SQL Editor هستند. هر بخش از فایل‌های نمونه را جداگانه اجرا کنید.

## تفاوت‌های نسخهٔ PostgreSQL با نسخهٔ SQL Server

- جدول‌ها در اسکیمای جداگانهٔ `traffic` هستند و نام جدول‌ها و ستون‌ها برای حفظ تطابق، با حروف بزرگ و داخل گیومه نوشته شده‌اند: `traffic."Person"`، `traffic."Car"`، `traffic."Violation"`.
- `VARBINARY(MAX)` به `bytea`، `DATETIME2(3)` به `timestamp(3) without time zone` و `DECIMAL(12,2)` به `numeric(12,2)` تبدیل شده است.
- `COUNT(*)` برای تطابق با `int` نسخهٔ SQL Server به `integer` تبدیل شده است.
- خروجی بولین `HasImage` به‌صورت `boolean` برمی‌گردد و طول تصویر با `octet_length` گرفته می‌شود.
- بررسی «کد ملی دقیقاً ده رقم 0 تا 9» با عبارت باقاعده و فهرست صریح ارقام `^[0123456789]{10}$` انجام می‌شود.
- شرط بازهٔ تاریخ مانند نسخهٔ اصلی است: `>=` شروع بازه و `<` روز بعد از پایان بازه.
- در نمونه‌های دستی ویرایش، برای خطای «رکورد پیدا نشد» از بلوک `DO` و `RAISE EXCEPTION` استفاده شده است.
- در Data API پروژه غیرفعال است؛ علاوه بر آن اسکیمای `traffic` به نقش‌های `anon` و `authenticated` دسترسی ندارد.

## اتصال

اطلاعات اتصال از داشبورد Supabase (بخش **Connect**) یا فایل موقت رمز در همین کامپیوتر تهیه می‌شود. قالب رشتهٔ اتصال Npgsql برای Transaction Pooler:

```text
Host=aws-0-eu-central-1.pooler.supabase.com;Port=6543;Database=postgres;Username=postgres.<project-ref>;Password=<db-password>;SSL Mode=Require;Trust Server Certificate=true;No Reset On Close=true;Max Auto Prepare=0
```

برای Vercel این رشته باید در Environment Variables با نام `Database__ConnectionString` قرار بگیرد. **نسخهٔ اصلی وب‌سایت در `TrafficViolation.Web/` با `Microsoft.Data.SqlClient` نوشته شده و به SQL Server وصل است**؛ نسخهٔ دوم و نمایشی متصل به Supabase در [`../TrafficViolation.Supabase/`](../TrafficViolation.Supabase/) قرار دارد. فایل‌های این پوشه پایگاه دادهٔ دوم را تعریف و مستند می‌کنند و کد نسخهٔ اصلی را تغییر نمی‌دهند.
