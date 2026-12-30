# فاز 1.3 — نهایی‌سازی طراحی دیتابیس و معماری SQL

> **وضعیت:** پیشنهاد نهایی‌شده — هیچ اسکریپتی اجرا نشده و هیچ اتصالی برای تغییر دیتابیس برقرار نشده است.
>
> **پایگاه داده هدف:** `TrafficViolationDB` روی نمونه پیش‌فرض `MSSQLSERVER` در سرور `DESKTOP-DGF2518`
>
> **احراز هویت:** Windows Authentication
>
> **محدوده:** دقیقاً سه جدول `Person`، `Car` و `Violation` با ستون‌های مصوب استاد؛ بدون ستون اضافه، بدون جدول مالکیت مستقل، بدون ORM و بدون Query Builder.

---

## 1. خلاصه طراحی

| موضوع | تصمیم نهایی |
|---|---|
| جدول‌ها | `dbo.Person`، `dbo.Car`، `dbo.Violation` |
| ستون‌های Person | `NationalId`، `FirstName`، `LastName`، `Image` |
| ستون‌های Car | `PlateNumber`، `VehicleType`، `ManufactureYear` |
| ستون‌های Violation | `PersonNationalId`، `PlateNumber`، `ViolationDateTime`، `ViolationType`، `FineAmount` |
| کلید اصلی Person | `NationalId` |
| کلید اصلی Car | `PlateNumber` |
| کلید اصلی Violation | ترکیب `(PersonNationalId, PlateNumber, ViolationDateTime)` |
| رابطه Person و Violation | یک‌به‌چند (`1:N`) |
| رابطه Car و Violation | یک‌به‌چند (`1:N`) |
| رابطه Person و Car | چند‌به‌چند (`M:N`) از طریق رکوردهای `Violation` |
| جدول مالکیت مستقل | ساخته نمی‌شود |
| رفتار حذف | `ON DELETE NO ACTION` برای هر دو Foreign Key |
| رفتار تغییر کلید | `ON UPDATE NO ACTION` برای هر دو Foreign Key |
| تصویر شخص | ستون `[Image]` با نوع `VARBINARY(MAX)` و قابل NULL |
| مبلغ جریمه | `DECIMAL(12,2)` غیرمنفی |
| تاریخ و زمان تخلف | `DATETIME2(3)` با دقت میلی‌ثانیه |
| اعتبارسنجی کد ملی | دقیقاً ۱۰ رقم ASCII با Collation صریح `Latin1_General_100_BIN2` |
| محدوده سال ساخت | هیچ CHECK محدوده‌ای وجود ندارد؛ صورت مسئله محدوده‌ای تعیین نکرده است |
| ثبت‌نام | سه عملیات مستقل: Person، Car، Violation |
| به‌روزرسانی | سه عملیات مستقل: Person، Car، Violation |
| ایجاد دیتابیس | در صورت وجود دیتابیس، `THROW 51000` و توقف؛ بدون `DROP DATABASE` |

**هیچ ستونی خارج از فهرست مصوب در هیچ‌یک از سه جدول وجود ندارد.**

---

## 2. مشخصات جداول

### 2.1 جدول `dbo.Person`

| ستون | نوع SQL Server | NULL | محدودیت | توضیح |
|---|---|---|---|---|
| `NationalId` | `VARCHAR(10)` | NOT NULL | `PK_Person`، `CK_Person_NationalId_Format` | کد ملی ۱۰ رقمی؛ صفرهای ابتدایی حفظ می‌شوند |
| `FirstName` | `NVARCHAR(50)` | NOT NULL | `CK_Person_FirstName_NotBlank` | نام؛ پشتیبانی از فارسی و یونیکد |
| `LastName` | `NVARCHAR(50)` | NOT NULL | `CK_Person_LastName_NotBlank` | نام خانوادگی |
| `Image` | `VARBINARY(MAX)` | NULL | `CK_Person_Image_NonEmpty` | تصویر شخص؛ در صورت وجود باید غیرخالی باشد |

**نکات `Person`:**

- `NationalId` از نوع `VARCHAR(10)` است تا صفر ابتدایی حفظ شود و عدد بزرگ محسوب نشود.
- CHECK کد ملی با Collation صریح باینری نوشته می‌شود:
  ```sql
  CHECK ((NationalId COLLATE Latin1_General_100_BIN2)
         LIKE '[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]')
  ```
  این تعریف دقیقاً ۱۰ رقم ASCII را می‌پذیرد و به Collation پیش‌فرض دیتابیس وابسته نیست. اعتبارسنجی رقم کنترلی در دیتابیس انجام نمی‌شود.
- نام ستون تصویر دقیقاً `Image` است و با کروشه `[Image]` نوشته می‌شود تا با واژه کلیدی نوع داده قدیمی اشتباه نشود.
- نوع ستون `VARBINARY(MAX)` است؛ خود ستون می‌تواند `NULL` باشد.
- CHECK فقط غیرخالی بودن بایت‌های تصویر را بررسی می‌کند. اعتبارسنجی اینکه محتوای بایت‌ها یک فایل تصویری واقعی است (مثلاً با Decode کردن تصویر) در لایه برنامه انجام می‌شود.
- سقف حجم تصویر در CHECK اعمال نشده است؛ چون سقف حجم یک نیاز کسب‌وکاری تأییدنشده است.

### 2.2 جدول `dbo.Car`

| ستون | نوع SQL Server | NULL | محدودیت | توضیح |
|---|---|---|---|---|
| `PlateNumber` | `NVARCHAR(20)` | NOT NULL | `PK_Car`، `CK_Car_PlateNumber_NotBlank` | شماره پلاک یکتا و غیرخالی |
| `VehicleType` | `NVARCHAR(50)` | NOT NULL | `CK_Car_VehicleType_NotBlank` | نوع خودرو؛ غیرخالی |
| `ManufactureYear` | `SMALLINT` | NOT NULL | — | سال ساخت؛ بدون CHECK محدوده |

**نکات `Car`:**

- `PlateNumber` کلید اصلی است و تکراری بودن آن در سطح دیتابیس رد می‌شود.
- CHECK پلاک فقط خالی نبودن را بررسی می‌کند و قالب دقیق پلاک را اجبار نمی‌کند؛ چون قالب دقیق و قواعد یکسان‌سازی باید تأیید شود.
- یکسان‌سازی قالب پلاک (مثلاً حذف فاصله‌ها یا تبدیل ارقام فارسی به لاتین) باید در لایه برنامه انجام شود؛ وگرنه دو نوشتار متفاوت از یک پلاک، دو خودروی متفاوت محسوب می‌شوند.
- `VehicleType` جایگزین مصوب برای نوع خودرو است و اجباری است.
- `ManufactureYear` از نوع `SMALLINT` و اجباری است. **هیچ CHECK محدوده‌ای برای آن تعریف نشده است**، چون صورت مسئله اصلی محدوده سال را مشخص نکرده است. تنها محدوده، دامنه نوع داده `SMALLINT` است. افزودن هر محدوده کسب‌وکاری آینده نیازمند تأیید جداگانه است.

### 2.3 جدول `dbo.Violation`

| ستون | نوع SQL Server | NULL | محدودیت | توضیح |
|---|---|---|---|---|
| `PersonNationalId` | `VARCHAR(10)` | NOT NULL | `PK_Violation`، `FK_Violation_Person` | کد ملی شخص متخلف |
| `PlateNumber` | `NVARCHAR(20)` | NOT NULL | `PK_Violation`، `FK_Violation_Car` | پلاک خودروی دخیل |
| `ViolationDateTime` | `DATETIME2(3)` | NOT NULL | `PK_Violation` | تاریخ و زمان وقوع تخلف با دقت میلی‌ثانیه |
| `ViolationType` | `NVARCHAR(100)` | NOT NULL | `CK_Violation_Type_NotBlank` | نوع تخلف؛ غیرخالی و به‌صورت متن |
| `FineAmount` | `DECIMAL(12,2)` | NOT NULL | `CK_Violation_FineAmount_NonNegative` | مبلغ جریمه؛ غیرمنفی |

**نکات `Violation`:**

- کلید اصلی ترکیبی از سه ستون `PersonNationalId`، `PlateNumber` و `ViolationDateTime` است.
- برای یک شخص و یک پلاک، چند تخلف در زمان‌های مختلف مجاز است؛ اما دو تخلف با همان شخص، همان پلاک و همان میلی‌ثانیه رد می‌شود.
- `DATETIME2(3)` دقت میلی‌ثانیه دارد و منطقه زمانی را ذخیره نمی‌کند. اگر لازم است منطقه زمانی یا UTC بودن مشخص باشد، باید `DATETIMEOFFSET(3)` یا قرارداد مشخص UTC بررسی و تأیید شود.
- `ViolationType` به‌صورت متن ذخیره می‌شود و جدول Lookup جداگانه‌ای برای آن ساخته نمی‌شود؛ چون صورت مسئله فقط سه جدول را الزام کرده است.
- `FineAmount` با `DECIMAL(12,2)` ذخیره می‌شود تا محاسبات پولی دقیق باشند. واحد پول (ریال یا تومان) در این طراحی مشخص نشده و باید تأیید شود.
- CHECK فعلی `FineAmount >= 0` است. اگر همه تخلفات باید جریمه مثبت داشته باشند، می‌توان پس از تأیید آن را به `FineAmount > 0` تغییر داد.
- ستون پرداخت در این طرح وجود ندارد؛ چون در نیازمندی‌ها ذکر نشده و مجموع جریمه‌ها بر اساس همه تخلفات محاسبه می‌شود.

---

## 3. ERD

```mermaid
erDiagram
    Person ||--o{ Violation : "commits (1:N)"
    Car ||--o{ Violation : "involved_in (1:N)"

    Person {
        VARCHAR NationalId PK "VARCHAR(10)"
        NVARCHAR FirstName "NVARCHAR(50)"
        NVARCHAR LastName "NVARCHAR(50)"
        VARBINARY Image "VARBINARY(MAX), NULL"
    }

    Car {
        NVARCHAR PlateNumber PK "NVARCHAR(20)"
        NVARCHAR VehicleType "NVARCHAR(50)"
        SMALLINT ManufactureYear "SMALLINT"
    }

    Violation {
        VARCHAR PersonNationalId PK,FK "VARCHAR(10)"
        NVARCHAR PlateNumber PK,FK "NVARCHAR(20)"
        DATETIME2 ViolationDateTime PK "DATETIME2(3)"
        NVARCHAR ViolationType "NVARCHAR(100)"
        DECIMAL FineAmount "DECIMAL(12,2)"
    }
```

نمایش متنی ساده:

```text
Person (1) ───────< (0..N) Violation (N..0) >─────── (1) Car
```

- هر رکورد `Violation` دقیقاً به یک `Person` و دقیقاً به یک `Car` اشاره می‌کند.
- هر `Person` می‌تواند صفر یا چند `Violation` داشته باشد.
- هر `Car` می‌تواند صفر یا چند `Violation` داشته باشد.
- `Violation` نقش جدول واسط رابطه چند‌به‌چند `Person` و `Car` را نیز دارد، اما فقط تخلفات را ثبت می‌کند.

---

## 4. روابط و قواعد یکپارچگی مرجع

| رابطه | نوع | Foreign Key | رفتار حذف | رفتار تغییر کلید |
|---|---|---|---|---|
| `Person` → `Violation` | یک‌به‌چند | `FK_Violation_Person (PersonNationalId) → Person(NationalId)` | `NO ACTION` | `NO ACTION` |
| `Car` → `Violation` | یک‌به‌چند | `FK_Violation_Car (PlateNumber) → Car(PlateNumber)` | `NO ACTION` | `NO ACTION` |

**توضیح رفتارها:**

- **حذف شخص یا خودروی دارای تخلف ممنوع است.** ابتدا باید تخلفات مرتبط به‌صورت کنترل‌شده حذف یا منتقل شوند. این کار از حذف ناخواسته سوابق جریمه جلوگیری می‌کند.
- **کلیدهای اصلی در عملیات معمول تغییر نمی‌کنند.** اگر کد ملی یا پلاک اشتباه ثبت شده باشد، اصلاح آن باید فرایند کنترل‌شده و تراکنشی داشته باشد.
- **حذف تخلف** به‌عنوان رکورد فرزند، محدودیتی از سوی این دو Foreign Key ندارد و در صورت نیاز توسط برنامه انجام می‌شود؛ هرچند حذف سوابق تخلف باید با ملاحظات حسابرسی انجام شود.
- **جدول مالکیت مستقل وجود ندارد.** رابطه شخص و خودرو فقط از طریق تخلفات قابل استخراج است؛ بنابراین برای خودرویی که هیچ تخلفی ندارد، مالک در دیتابیس مشخص نیست. این دقیقاً تابع الزام صورت مسئله است.

### محدودیت‌های CHECK

| جدول | نام محدودیت | قاعده |
|---|---|---|
| `Person` | `CK_Person_NationalId_Format` | دقیقاً ۱۰ رقم ASCII با Collation صریح `Latin1_General_100_BIN2` |
| `Person` | `CK_Person_FirstName_NotBlank` | نام پس از حذف فاصله‌های ابتدایی و انتهایی خالی نباشد |
| `Person` | `CK_Person_LastName_NotBlank` | نام خانوادگی پس از حذف فاصله‌های ابتدایی و انتهایی خالی نباشد |
| `Person` | `CK_Person_Image_NonEmpty` | تصویر `NULL` است یا حداقل یک بایت دارد |
| `Car` | `CK_Car_PlateNumber_NotBlank` | پلاک پس از حذف فاصله‌های ابتدایی و انتهایی خالی نباشد |
| `Car` | `CK_Car_VehicleType_NotBlank` | نوع خودرو پس از حذف فاصله‌های ابتدایی و انتهایی خالی نباشد |
| `Violation` | `CK_Violation_Type_NotBlank` | نوع تخلف پس از حذف فاصله‌های ابتدایی و انتهایی خالی نباشد |
| `Violation` | `CK_Violation_FineAmount_NonNegative` | مبلغ جریمه بزرگ‌تر یا مساوی صفر باشد |

**برای `ManufactureYear` هیچ CHECK محدوده‌ای وجود ندارد.**

### ایندکس‌ها و کارایی

| نام | نوع | ستون‌های کلید | ستون‌های Include | پشتیبانی از |
|---|---|---|---|---|
| `PK_Person` | Clustered PK | `Person(NationalId)` | — | جستجو و یکتایی شخص |
| `PK_Car` | Clustered PK | `Car(PlateNumber)` | — | جستجو و یکتایی خودرو |
| `PK_Violation` | Clustered PK | `Violation(PersonNationalId, PlateNumber, ViolationDateTime)` | — | یکتایی رکورد تخلف |
| `IX_Violation_Person_DateTime` | Nonclustered | `Violation(PersonNationalId, ViolationDateTime)` | `PlateNumber, ViolationType, FineAmount` | Query 3 و Query 4 |
| `IX_Violation_Plate_Person` | Nonclustered | `Violation(PlateNumber, PersonNationalId)` | `ViolationDateTime, ViolationType, FineAmount` | Query 5 |

---

## 5. ساختار فایل‌ها و ترتیب اجرا

```text
database/
  Scripts/
    01_CreateDatabase.sql
    02_CreateTables.sql
    03_AddConstraints.sql
    04_InsertTestData.sql
  Queries/
    01_InsertOperations.sql
    02_UpdateOperations.sql
    03_PersonVehicleInquiry.sql
    04_PersonDateRangeInquiry.sql
    05_VehicleInquiry.sql

docs/
  Phase-1-Database-Design.md
```

### رفتار ایمنی `01_CreateDatabase.sql`

- اگر `TrafficViolationDB` وجود نداشته باشد، دیتابیس ساخته می‌شود.
- اگر دیتابیس از قبل وجود داشته باشد، اسکریپت با `THROW 51000` متوقف می‌شود و هیچ تغییری روی دیتابیس موجود اعمال نمی‌کند.
- اسکریپت هیچ‌گاه `DROP DATABASE` اجرا نمی‌کند.
- پس از خطای ۵۱۰۰۰ باید وجود و هویت دیتابیس موجود به‌صورت دستی در SSMS بررسی شود. ادامه کار فقط پس از تصمیم صریح انسانی مجاز است.

### ترتیب اجرا پس از تأیید

1. **Preflight دستی در SSMS:** اتصال با Windows Authentication به `DESKTOP-DGF2518` و بررسی اینکه دیتابیس `TrafficViolationDB` از قبل وجود ندارد. اگر وجود دارد، اجرای اسکریپت‌ها متوقف شود تا وضعیت به‌صورت دستی بررسی شود.
2. `database/Scripts/01_CreateDatabase.sql` — ایجاد دیتابیس؛ در صورت وجود، خطای ۵۱۰۰۰ و توقف.
3. `database/Scripts/02_CreateTables.sql` — ایجاد سه جدول با ستون‌های مصوب.
4. `database/Scripts/03_AddConstraints.sql` — افزودن PK، FK، CHECK و ایندکس‌ها.
5. `database/Scripts/04_InsertTestData.sql` — درج داده آزمایشی ساختگی در یک تراکنش.
6. تست‌های خواندنی با `Queries/03`، `Queries/04` و `Queries/05`.
7. در صورت نیاز به تست نوشتن روی دیتابیس آزمایشی:
   - هر یک از عملیات‌های `Queries/01` (به‌صورت جداگانه) برای ثبت شخص، خودرو یا تخلف.
   - هر یک از عملیات‌های `Queries/02` (به‌صورت جداگانه) برای به‌روزرسانی شخص، خودرو یا تخلف.

**هشدار:** اسکریپت‌های ۰۲ تا ۰۴ برای اجرای یک‌بار روی دیتابیس تازه طراحی شده‌اند و `DROP` ندارند. اجرای دوباره آن‌ها به خطای شیء تکراری یا کلید تکراری منجر می‌شود و نباید برای دور زدن خطا از `DROP` استفاده شود.

---

## 6. طراحی Queryها

> **جدایی SSMS از Backend:** فایل‌های `Queries` اسکریپت‌های تست دستی SSMS هستند. `GO` جداکننده Batch سمت کلاینت است و بخشی از T-SQL نیست؛ هرگز نباید به `SqlCommand` ارسال شود. `USE` نیز نباید در متن دستور Backend باشد؛ دیتابیس از طریق `Initial Catalog=TrafficViolationDB` در Connection String انتخاب می‌شود. بخش‌های `DECLARE` فقط برای تست دستی هستند و در Backend باید با `SqlParameter` جایگزین شوند. هر Endpoint فقط یک Operation Batch را اجرا می‌کند. هیچ مقداری نباید با الحاق رشته وارد SQL شود.

### Query 1 — سه عملیات مستقل ثبت‌نام

**فایل:** `database/Queries/01_InsertOperations.sql`

سه Batch مستقل در یک فایل قرار دارند. هر Batch فقط یک `INSERT` دارد، تراکنش مستقل خودش را با `BEGIN TRANSACTION` / `COMMIT TRANSACTION` مدیریت می‌کند و در `TRY/CATCH` با `SET XACT_ABORT ON` در صورت خطا `ROLLBACK TRANSACTION` انجام می‌دهد و خطا را با `THROW` دوباره بالا می‌آورد. خطای یک عملیات فقط همان عملیات را برمی‌گرداند.

ساختار مشترک هر سه عملیات:

```sql
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    /* INSERT مربوط به همان عملیات */

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    ;THROW;
END CATCH;
```

| عملیات | هدف | دستور | پارامترها | رفتار مستقل |
|---|---|---|---|---|
| **1A** | ثبت شخص جدید | `INSERT INTO dbo.Person (NationalId, FirstName, LastName, [Image]) VALUES (...)` | `@NationalId`، `@FirstName`، `@LastName`، `@Image` | فقط شخص را درج می‌کند؛ نیازی به خودرو یا تخلف ندارد |
| **1B** | ثبت خودروی جدید | `INSERT INTO dbo.Car (PlateNumber, VehicleType, ManufactureYear) VALUES (...)` | `@PlateNumber`، `@VehicleType`، `@ManufactureYear` | فقط خودرو را درج می‌کند؛ نیازی به شخص یا تخلف ندارد |
| **1C** | ثبت تخلف برای شخص و خودروی **قبلاً ثبت‌شده** | `INSERT INTO dbo.Violation (PersonNationalId, PlateNumber, ViolationDateTime, ViolationType, FineAmount) VALUES (...)` | `@PersonNationalId`، `@PlateNumber`، `@ViolationDateTime`، `@ViolationType`، `@FineAmount` | هیچ شخص یا خودرویی نمی‌سازد و به 1A یا 1B وابسته نیست |

**نمونه 1A:** `0056789012` / زهرا محمدی / `Image = NULL`  
**نمونه 1B:** پلاک `91س234-56` / `VehicleType = N'کوییک'` / `ManufactureYear = 2022`  
**نمونه 1C:** شخص `0045678901` و خودروی `34ه567-89` (هر دو از `04_InsertTestData.sql`) / زمان `2026-12-22T10:30:00.000` / نوع `N'سرعت غیرمجاز'` / مبلغ `2000000.00`

نکات:

- اگر شخص یا خودروی ارجاع‌شده در 1C وجود نداشته باشد، Foreign Key مانع درج می‌شود و تراکنش همان Batch برمی‌گردد.
- اجرای دوباره هر Batch با همان کلیدهای نمونه به خطای Primary Key و Rollback همان Batch منجر می‌شود؛ Batchهای دیگر تحت تأثیر قرار نمی‌گیرند.
- `SELECT` انتهای هر Batch فقط برای مشاهده نتیجه در SSMS است و بخشی از قرارداد خروجی API نیست.

---

### Query 2 — سه عملیات مستقل به‌روزرسانی

**فایل:** `database/Queries/02_UpdateOperations.sql`

سه Batch مستقل در یک فایل قرار دارند. هر Batch فقط یک `UPDATE` دارد، تراکنش مستقل خودش را مدیریت می‌کند و در `TRY/CATCH` با `SET XACT_ABORT ON` در صورت خطا Rollback انجام می‌دهد. اگر کلید پیدا نشود، `THROW` با شماره خطای مخصوص همان عملیات اجرا می‌شود. ستون‌های کلید اصلی هیچ‌گاه تغییر نمی‌کنند.

| عملیات | هدف | شرط `WHERE` | ستون‌های به‌روزرسانی‌شده | خطای عدم یافتن رکورد |
|---|---|---|---|---|
| **2A** | به‌روزرسانی شخص | `NationalId = @NationalId` | `FirstName`، `LastName`، `[Image]` | `THROW 51001` |
| **2B** | به‌روزرسانی خودرو | `PlateNumber = @PlateNumber` | `VehicleType`، `ManufactureYear` | `THROW 51002` |
| **2C** | به‌روزرسانی تخلف | `PersonNationalId = @PersonNationalId AND PlateNumber = @ViolationPlate AND ViolationDateTime = @ViolationDateTime` | `ViolationType`، `FineAmount` | `THROW 51003` |

**نمونه 2A:** شخص `0012345678` / `FirstName = N'علی'` / `LastName = N'رضایی'` / تصویر GIF معتبر ۳۴ بایتی  
**نمونه 2B:** خودروی `12ب345-67` / `VehicleType = N'پژو 207'` / `ManufactureYear = 2019`  
**نمونه 2C:** کلید تخلف V1 (`0012345678`، `12ب345-67`، `2026-11-05T08:15:30.000`) / `ViolationType = N'سرعت غیرمجاز'` / `FineAmount = 2700000.00`

نمونه دستور 2C:

```sql
UPDATE dbo.Violation
SET
    ViolationType = @ViolationType,
    FineAmount    = @FineAmount
WHERE PersonNationalId  = @PersonNationalId
  AND PlateNumber       = @ViolationPlate
  AND ViolationDateTime = @ViolationDateTime;

IF @@ROWCOUNT = 0
BEGIN
    ;THROW 51003, N'Violation not found for the supplied composite primary key.', 1;
END;
```

نکات:

- هر سه عملیات کاملاً مستقل‌اند؛ اجرای 2A نیازی به 2B یا 2C ندارد و برعکس.
- شکست در یک عملیات فقط تراکنش همان عملیات را برمی‌گرداند. عملیات‌های دیگری که قبلاً با موفقیت Commit شده‌اند باقی می‌مانند.
- به‌روزرسانی شخص و خودرو «جایگزینی کامل ستون‌های غیرکلیدی» است. در 2A ارسال `NULL` برای `@Image` تصویر قبلی را پاک می‌کند؛ اگر باید `NULL` به معنی «تصویر را تغییر نده» باشد، باید منطق جداگانه طراحی و تأیید شود.
- `SELECT`های انتهای هر Batch فقط برای تأیید دستی در SSMS هستند.

---

### Query 3 — جستجو با کد ملی: تصویر شخص، پلاک‌ها و مجموع جریمه هر پلاک

**فایل:** `database/Queries/03_PersonVehicleInquiry.sql`

**منطق:** دو Result Set در یک دستور:

1. پروفایل شخص به‌همراه تصویر خام `Image`؛ فقط یک ردیف.
2. مجموع جریمه به تفکیک پلاک برای همان شخص.

دلیل دو Result Set این است که تصویر به‌ازای هر پلاک تکرار نشود. اگر شخص وجود داشته باشد ولی تخلفی نداشته باشد، Result Set اول برمی‌گردد و دومی خالی است. اگر کد ملی وجود نداشته باشد، هر دو خالی هستند. در ADO.NET بعد از خواندن Result Set اول، متد `NextResult()` صدا زده می‌شود.

```sql
SELECT
    p.NationalId,
    p.FirstName,
    p.LastName,
    p.[Image],
    CAST(CASE WHEN p.[Image] IS NULL THEN 0 ELSE 1 END AS BIT) AS HasImage
FROM dbo.Person AS p
WHERE p.NationalId = @NationalId;

SELECT
    v.PlateNumber,
    SUM(v.FineAmount) AS TotalFine,
    COUNT(*) AS ViolationCount
FROM dbo.Violation AS v
WHERE v.PersonNationalId = @NationalId
GROUP BY v.PlateNumber
ORDER BY v.PlateNumber ASC;
```

---

### Query 4 — جستجوی تخلفات با کد ملی و بازه تاریخ

**فایل:** `database/Queries/04_PersonDateRangeInquiry.sql`

**منطق:** بازه تاریخ **دوطرفه شامل** است. برای اینکه رکوردهای روز آخر با ساعت غیرصفر از قلم نیفتند، شرط به‌صورت نیمه‌باز نوشته می‌شود:

```sql
v.ViolationDateTime >= @FromDate
AND v.ViolationDateTime < DATEADD(DAY, 1, @ToDate)
```

اگر `@FromDate > @ToDate` باشد، خطای ۵۱۰۱۰ برگردانده می‌شود. خروجی شامل اطلاعات شخص، پلاک، نوع و سال ساخت خودرو، زمان، نوع تخلف و مبلغ جریمه است و بر اساس زمان نزولی مرتب می‌شود. این دستور یک Result Set برمی‌گرداند.

```sql
IF @FromDate > @ToDate
BEGIN
    ;THROW 51010, N'@FromDate must be less than or equal to @ToDate.', 1;
END;

SELECT
    v.PersonNationalId,
    p.FirstName,
    p.LastName,
    v.PlateNumber,
    c.VehicleType,
    c.ManufactureYear,
    v.ViolationDateTime,
    v.ViolationType,
    v.FineAmount
FROM dbo.Violation AS v
INNER JOIN dbo.Person AS p
    ON p.NationalId = v.PersonNationalId
INNER JOIN dbo.Car AS c
    ON c.PlateNumber = v.PlateNumber
WHERE v.PersonNationalId = @NationalId
  AND v.ViolationDateTime >= @FromDate
  AND v.ViolationDateTime < DATEADD(DAY, 1, @ToDate)
ORDER BY v.ViolationDateTime DESC, v.PlateNumber ASC;
```

---

### Query 5 — جستجو با پلاک: اشخاص و مجموع جریمه هر شخص

**فایل:** `database/Queries/05_VehicleInquiry.sql`

**منطق:** دو Result Set:

1. اطلاعات خودروی مورد جستجو (یک ردیف در صورت وجود پلاک).
2. اشخاصی که برای این پلاک تخلف دارند، به‌همراه مجموع جریمه هر شخص.

اگر پلاک وجود داشته باشد ولی تخلفی نداشته باشد، Result Set اول برمی‌گردد و دومی خالی است. اگر پلاک وجود نداشته باشد، هر دو خالی هستند. در ADO.NET بعد از خواندن Result Set اول، متد `NextResult()` صدا زده می‌شود.

```sql
SELECT
    c.PlateNumber,
    c.VehicleType,
    c.ManufactureYear
FROM dbo.Car AS c
WHERE c.PlateNumber = @PlateNumber;

SELECT
    p.NationalId,
    p.FirstName,
    p.LastName,
    SUM(v.FineAmount) AS TotalFine,
    COUNT(*) AS ViolationCount
FROM dbo.Violation AS v
INNER JOIN dbo.Person AS p
    ON p.NationalId = v.PersonNationalId
WHERE v.PlateNumber = @PlateNumber
GROUP BY p.NationalId, p.FirstName, p.LastName
ORDER BY TotalFine DESC, p.LastName ASC, p.FirstName ASC;
```

---

### 6.6 قواعد سازگاری ADO.NET

- فایل‌های `Queries` برای SSMS هستند؛ متن دستور Backend باید از Operation موردنظر استخراج شود.
- `GO` بخشی از T-SQL نیست و هرگز نباید در `SqlCommand.CommandText` قرار بگیرد.
- `USE [TrafficViolationDB]` نباید در متن دستور Backend باشد؛ دیتابیس از طریق `Initial Catalog=TrafficViolationDB` در Connection String انتخاب شود.
- `DECLARE`های نمونه SSMS باید حذف شوند و همان پارامترها با `SqlParameter` و `SqlDbType` مناسب ارسال شوند.
- هر `SqlCommand` فقط یک عملیات را اجرا می‌کند: یکی از 1A، 1B، 1C، 2A، 2B، 2C، 3، 4 یا 5.
- Query 3 و Query 5 هر کدام دو Result Set برمی‌گردانند؛ پس از خواندن Result Set اول باید `SqlDataReader.NextResult()` فراخوانی شود.
- Query 4 یک Result Set برمی‌گرداند.
- Query 1 و Query 2 از `SqlTransaction` (یا تراکنش T-SQL داخل Batch) برای اتمیک بودن همان عملیات استفاده می‌کنند؛ در صورت خطا `ROLLBACK` و بازگرداندن خطا انجام می‌شود.
- از `SqlConnection`، `SqlCommand`، `SqlParameter`، `SqlDataReader` و در صورت نیاز `SqlTransaction` استفاده می‌شود.
- استفاده از `CommandBehavior.SequentialAccess` برای خواندن تصویر در Query 3 توصیه می‌شود.
- عدم الحاق مقادیر کاربر به متن SQL.
- عدم استفاده از Entity Framework، ORM یا Query Builder.

---

## 7. داده آزمایشی و سناریوهای تست

### 7.1 داده‌های `04_InsertTestData.sql`

**اشخاص:**

| کد ملی | نام | تصویر | تعداد تخلف اولیه |
|---|---|---|---|
| `0012345678` | علی رضایی | GIF معتبر ۱×۱ (۳۴ بایت) | ۳ |
| `0023456789` | مریم احمدی | NULL | ۲ |
| `0034567890` | حسن کریمی | NULL | ۱ |
| `0045678901` | نرگس حسینی | NULL | ۰ |

**خودروها:**

| پلاک | VehicleType | ManufactureYear | تعداد تخلف اولیه |
|---|---|---|---|
| `12ب345-67` | پژو 206 | 2018 | ۳ |
| `45ج678-12` | ساینا | 2020 | ۲ |
| `78د901-34` | سمند | 2015 | ۱ |
| `34ه567-89` | تارا | 2023 | ۰ |

**تخلفات:**

| # | PersonNationalId | PlateNumber | ViolationDateTime | ViolationType | FineAmount |
|---|---|---|---|---|---|
| V1 | `0012345678` | `12ب345-67` | `2026-11-05 08:15:30.000` | سرعت غیرمجاز | 2,500,000.00 |
| V2 | `0012345678` | `12ب345-67` | `2026-12-01 17:45:10.500` | عبور از چراغ قرمز | 1,800,000.00 |
| V3 | `0012345678` | `45ج678-12` | `2026-12-10 09:00:00.000` | پارک ممنوع | 500,000.00 |
| V4 | `0023456789` | `12ب345-67` | `2026-11-20 22:05:45.250` | سرعت غیرمجاز | 3,200,000.00 |
| V5 | `0023456789` | `78د901-34` | `2026-12-15 12:30:00.000` | استفاده از تلفن همراه | 1,000,000.00 |
| V6 | `0034567890` | `45ج678-12` | `2026-12-18 19:10:05.750` | حرکت خلاف جهت | 1,500,000.00 |

جمع کل اولیه: ۴ شخص، ۴ خودرو، ۶ تخلف. همه داده‌ها ساختگی هستند.

### 7.2 اعتبارسنجی تصویر آزمایشی

تصویر آزمایشی شخص `0012345678` یک فایل **GIF89a معتبر** با مشخصات زیر است:

- طول: ۳۴ بایت
- ابعاد: ۱×۱ پیکسل
- فرمت: GIF، ۸ بیت ایندکس‌شده
- هدر: `GIF89a`

بایت‌های Hex:

```text
0x47494638396101000100800000000000FFFFFF2C00000000010001000002014C003B
```

اعتبار فایل با Decode کردن این بایت‌ها توسط `System.Drawing.Image.FromStream` در .NET بررسی شد و تصویر با موفقیت Decode شد. این بررسی یک تست محلی خارج از SQL Server بود و هیچ SQLی اجرا نشد. در برنامه کاربردی، اعتبارسنجی محتوای تصویر باید در لایه برنامه انجام شود.

### 7.3 سناریوهای تست دستی

سناریوهای خواندنی روی داده اولیه (قبل از اجرای Query 1 و Query 2) تعریف شده‌اند. سناریوهای نوشتن مستقل‌اند و ترتیب اجرای آن‌ها نباید به‌عنوان وابستگی در نظر گرفته شود.

| شناسه | سناریو | نتیجه مورد انتظار |
|---|---|---|
| T-01 | اجرای `04_InsertTestData.sql` روی دیتابیس تازه | ۴ شخص، ۴ خودرو و ۶ تخلف درج می‌شوند؛ هیچ خطایی رخ نمی‌دهد |
| T-02 | Query 3 برای `0012345678` | Result Set 1: یک ردیف علی رضایی با `Image` معتبر ۳۴ بایتی و `HasImage = 1`. Result Set 2: دو ردیف؛ `12ب345-67` با جمع 4,300,000 و تعداد ۲، و `45ج678-12` با جمع 500,000 و تعداد ۱ |
| T-03 | Query 3 برای `0045678901` (قبل از 1C) | Result Set 1: یک ردیف با `Image = NULL` و `HasImage = 0`؛ Result Set 2 خالی |
| T-04 | Query 3 برای کد ملی ناموجود مثل `9999999999` | هر دو Result Set خالی |
| T-05 | Query 4 برای `0012345678` با بازه `2026-12-01` تا `2026-12-10` | دو ردیف با `VehicleType = 'پژو 206'` و `ManufactureYear = 2018`: ردیف V3 در `2026-12-10 09:00:00.000` و ردیف V2 در `2026-12-01 17:45:10.500`؛ جمع 2,300,000؛ رکورد روز آخر با وجود ساعت ۰۹:۰۰ شامل می‌شود |
| T-06 | Query 4 برای `0012345678` با بازه `2026-11-01` تا `2026-12-31` | سه ردیف با جمع 4,800,000 |
| T-07 | Query 4 با `@FromDate = '2026-12-31'` و `@ToDate = '2026-12-01'` | خطای ۵۱۰۱۰؛ هیچ ردیفی برنمی‌گردد |
| T-08 | Query 5 برای `12ب345-67` | Result Set 1: پلاک `12ب345-67`، `VehicleType = 'پژو 206'`، `ManufactureYear = 2018`. Result Set 2: علی رضایی با جمع 4,300,000 و تعداد ۲؛ مریم احمدی با جمع 3,200,000 و تعداد ۱؛ ترتیب بر اساس جمع نزولی |
| T-09 | Query 5 برای `34ه567-89` (قبل از 1C) | Result Set 1: پلاک `34ه567-89`، `VehicleType = 'تارا'`، `ManufactureYear = 2023`؛ Result Set 2 خالی |
| T-10 | Query 5 برای پلاک ناموجود | هر دو Result Set خالی |
| T-11 | Query 1A به‌تنهایی: ثبت شخص `0056789012` | درج موفق زهرا محمدی با `Image = NULL`؛ هیچ خودرو یا تخلفی ساخته نمی‌شود. Query 3 برای `0056789012`: Result Set 1 یک ردیف با `Image = NULL` و `HasImage = 0`، Result Set 2 خالی. اجرای دوباره 1A به خطای PK و Rollback همان Batch منجر می‌شود |
| T-12 | Query 1B به‌تنهایی: ثبت خودروی `91س234-56` | درج موفق خودروی `کوییک` سال ۲۰۲۲؛ هیچ شخص یا تخلفی ساخته نمی‌شود. Query 5 برای `91س234-56`: Result Set 1 خودروی `کوییک` ۲۰۲۲، Result Set 2 خالی. اجرای دوباره 1B به خطای PK و Rollback همان Batch منجر می‌شود |
| T-13 | Query 1C به‌تنهایی: ثبت تخلف برای نرگس حسینی `0045678901` و خودروی `34ه567-89` با مبلغ 2,000,000 در `2026-12-22 10:30:00.000` | درج موفق یک تخلف؛ هیچ شخص یا خودروی جدیدی ساخته نمی‌شود و نیازی به 1A یا 1B نیست. Query 3 برای `0045678901`: Result Set 1 با `Image = NULL` و `HasImage = 0`، Result Set 2 شامل `34ه567-89` با جمع 2,000,000 و تعداد ۱. Query 5 برای `34ه567-89`: Result Set 1 خودروی `تارا` ۲۰۲۳، Result Set 2 شامل نرگس حسینی با جمع 2,000,000 و تعداد ۱. اجرای دوباره 1C به خطای PK ترکیبی و Rollback همان Batch منجر می‌شود |
| T-14 | Query 1A/1B/1C با کلیدهای مستقل و یک خطای عمدی در یکی از آن‌ها | Batchهای موفق Commit می‌شوند و فقط Batch ناموفق Rollback می‌شود؛ هیچ Rollback سراسری سه‌گانه‌ای وجود ندارد |
| T-15 | Query 2A به‌تنهایی روی `0012345678` | به‌روزرسانی موفق شخص؛ تصویر علی همچنان GIF معتبر ۳۴ بایتی است. Query 5 برای `12ب345-67` بدون اجرای 2B همچنان `پژو 206` سال ۲۰۱۸ را نشان می‌دهد و در Query 4 مبلغ V1 بدون اجرای 2C همچنان 2,500,000 است. کد ملی ناموجود باعث خطای ۵۱۰۰۱ و Rollback همان Batch می‌شود |
| T-16 | Query 2B به‌تنهایی روی `12ب345-67` | خودروی `12ب345-67` دارای `VehicleType = 'پژو 207'` و `ManufactureYear = 2019` می‌شود؛ شخص و تخلفات تغییری نمی‌کنند. پلاک ناموجود باعث خطای ۵۱۰۰۲ و Rollback همان Batch می‌شود |
| T-17 | Query 2C به‌تنهایی روی V1 | مبلغ V1 به 2,700,000 تغییر می‌کند؛ Query 3 برای علی: `12ب345-67` جمع 4,500,000 و `45ج678-12` جمع 500,000 (جمع کل 5,000,000). کلید ترکیبی ناموجود باعث خطای ۵۱۰۰۳ و Rollback همان Batch می‌شود |
| T-18 | اجرای کامل 2A، 2B و 2C روی داده اولیه | همه تغییرات سه Batch اعمال می‌شوند: خودروی `12ب345-67` برابر `پژو 207` سال ۲۰۱۹؛ علی برای `12ب345-67` جمع 4,500,000؛ مریم برای `12ب345-67` جمع 3,200,000؛ تصویر علی همچنان معتبر است |
| T-19 | شکست یکی از Batchهای Query 2 پس از موفقیت Batch دیگر | فقط همان Batch برمی‌گردد؛ تغییر Batch موفقِ قبلی باقی می‌ماند. مثلاً اگر 2A موفق و 2B ناموفق باشد، تغییر شخص حفظ می‌شود |
| T-20 | اجرای `DELETE` روی شخص یا خودروی دارای تخلف | توسط Foreign Key رد می‌شود (`NO ACTION`) |
| T-21 | تست‌های منفی محدودیت‌ها (بخش 7.4) | هر مورد نقض محدودیت باید با خطای CHECK، PK یا FK رد شود |

### 7.4 تست‌های منفی محدودیت‌ها

| ورودی نامعتبر | محدودیت مورد انتظار |
|---|---|
| کد ملی ۹ رقمی، دارای حرف، یا دارای رقم غیر ASCII | `CK_Person_NationalId_Format` |
| نام یا نام خانوادگی خالی/فقط فاصله | `CK_Person_FirstName_NotBlank` یا `CK_Person_LastName_NotBlank` |
| `Image = 0x` (بایت خالی) | `CK_Person_Image_NonEmpty` |
| پلاک خالی یا فقط فاصله | `CK_Car_PlateNumber_NotBlank` |
| `VehicleType` خالی یا فقط فاصله | `CK_Car_VehicleType_NotBlank` |
| `ViolationType` خالی | `CK_Violation_Type_NotBlank` |
| `FineAmount` منفی | `CK_Violation_FineAmount_NonNegative` |
| تخلف با کد ملی یا پلاک ناموجود | `FK_Violation_Person` یا `FK_Violation_Car` |
| تکرار دقیق سه ستون کلید اصلی تخلف | `PK_Violation` |

> برای `ManufactureYear` تست منفی محدوده وجود ندارد؛ چون هیچ CHECK محدوده‌ای تعریف نشده و صورت مسئله محدوده‌ای تعیین نکرده است. مقدار فقط باید با نوع `SMALLINT` سازگار باشد.

---

## 8. نقشه پارامترهای ADO.NET

| Query / Operation | پارامتر | `SqlDbType` | اندازه / نکته |
|---|---|---|---|
| 1A Person | `@NationalId` | `VarChar` | 10 |
| 1A Person | `@FirstName`, `@LastName` | `NVarChar` | 50 |
| 1A Person | `@Image` | `VarBinary` | `-1` برای `MAX`؛ در صورت NULL بودن `DBNull.Value` |
| 1B Car | `@PlateNumber` | `NVarChar` | 20 |
| 1B Car | `@VehicleType` | `NVarChar` | 50 |
| 1B Car | `@ManufactureYear` | `SmallInt` | — |
| 1C Violation | `@PersonNationalId` | `VarChar` | 10 |
| 1C Violation | `@PlateNumber` | `NVarChar` | 20 |
| 1C Violation | `@ViolationDateTime` | `DateTime2` | Scale = 3 |
| 1C Violation | `@ViolationType` | `NVarChar` | 100 |
| 1C Violation | `@FineAmount` | `Decimal` | Precision = 12, Scale = 2 |
| 2A Person | `@NationalId` | `VarChar` | 10 |
| 2A Person | `@FirstName`, `@LastName` | `NVarChar` | 50 |
| 2A Person | `@Image` | `VarBinary` | `-1` برای `MAX`؛ `NULL` تصویر را پاک می‌کند |
| 2B Car | `@PlateNumber` | `NVarChar` | 20 |
| 2B Car | `@VehicleType` | `NVarChar` | 50 |
| 2B Car | `@ManufactureYear` | `SmallInt` | — |
| 2C Violation | `@PersonNationalId` | `VarChar` | 10؛ بخش اول کلید تخلف |
| 2C Violation | `@ViolationPlate` | `NVarChar` | 20؛ بخش دوم کلید تخلف |
| 2C Violation | `@ViolationDateTime` | `DateTime2` | Scale = 3؛ بخش سوم کلید تخلف |
| 2C Violation | `@ViolationType` | `NVarChar` | 100 |
| 2C Violation | `@FineAmount` | `Decimal` | Precision = 12, Scale = 2 |
| 3 Inquiry | `@NationalId` | `VarChar` | 10 |
| 4 Inquiry | `@NationalId` | `VarChar` | 10 |
| 4 Inquiry | `@FromDate`, `@ToDate` | `Date` | بازه دوطرفه شامل |
| 5 Inquiry | `@PlateNumber` | `NVarChar` | 20 |

---

## 9. موارد باقی‌مانده برای تأیید (بدون تغییر در ساختار مصوب)

| # | موضوع | وضعیت نهایی |
|---|---|---|
| C1 | بررسی رقم کنترلی کد ملی | در دیتابیس فقط ۱۰ رقم ASCII با Collation باینری بررسی می‌شود؛ رقم کنترلی در دیتابیس بررسی نمی‌شود |
| C2 | یکسان‌سازی پلاک | قالب دقیق پلاک در CHECK اجبار نمی‌شود؛ یکسان‌سازی در لایه برنامه انجام می‌شود |
| C3 | اعتبار و حجم تصویر | اعتبار فایل تصویری در لایه برنامه بررسی می‌شود؛ سقف حجم هنوز تعیین نشده است |
| C4 | واحد پول و جریمه صفر | واحد پول مشخص نیست؛ CHECK فعلی `FineAmount >= 0` است |
| C5 | وضعیت پرداخت | ستونی اضافه نشده و مجموع جریمه‌ها همه تخلفات را شامل می‌شود |
| C6 | منطقه زمانی زمان تخلف | `DATETIME2(3)` بدون منطقه زمانی است |
| C7 | رفتار حذف/تغییر کلید | `NO ACTION` برای هر دو Foreign Key |
| C8 | خروجی Query 3 و 5 | دو Result Set برای جلوگیری از تکرار تصویر/اطلاعات خودرو؛ نیازمند `NextResult()` |
| C9 | Query 1 | سه عملیات مستقل 1A، 1B و 1C؛ هر کدام تراکنش جداگانه |
| C10 | Query 2 | سه عملیات مستقل 2A، 2B و 2C؛ هر کدام تراکنش و خطای جداگانه؛ 2A جایگزین کامل ستون‌های غیرکلیدی شخص است |
| C11 | نام دیتابیس و Collation | `TrafficViolationDB` با Collation پیش‌فرض سرور (`Arabic_CI_AS`)؛ CHECK کد ملی Collation صریح خودش را دارد |
| C12 | محدوده سال ساخت | هیچ CHECK محدوده‌ای وجود ندارد؛ در صورت نیاز به محدوده کسب‌وکاری باید جداگانه تأیید شود |
| C13 | دیتابیس موجود | `01_CreateDatabase.sql` با خطای ۵۱۰۰۰ متوقف می‌شود و بررسی دستی الزامی است؛ هیچ `DROP DATABASE` وجود ندارد |

---

## 10. وضعیت اجرا

- هیچ SQLی اجرا نشده است.
- دیتابیس `TrafficViolationDB` ایجاد نشده است.
- هیچ جدول، محدودیت، داده آزمایشی یا تغییری در SQL Server اعمال نشده است.
- هیچ پکیجی نصب نشده و پیاده‌سازی Frontend یا Backend شروع نشده است.
- تصویر آزمایشی فقط به‌صورت محلی با .NET اعتبارسنجی شد و هیچ اتصالی به SQL Server برقرار نشد.
- این سند و فایل‌های SQL فقط پیشنهاد نهایی‌شده هستند و پس از تأیید شما قابل اجرا خواهند بود.
