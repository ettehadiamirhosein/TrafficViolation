/*
    نسخهٔ Supabase (PostgreSQL) — ۱ از ۲: ساخت اسکیما، جدول‌ها، کلیدها و ایندکس‌ها
    این فایل جدا از نسخهٔ SQL Server است و جدول‌ها را در اسکیمای traffic می‌سازد.
    برای اجرا در Supabase SQL Editor، ابتدا این فایل و سپس 02_InsertTestData.sql را اجرا کنید.
*/

BEGIN;

CREATE SCHEMA traffic;

-- ۱. افراد: کد ملی، نام، نام خانوادگی و تصویر
CREATE TABLE traffic."Person"
(
    "NationalId" varchar(10) NOT NULL,
    "FirstName"  varchar(50) NOT NULL,
    "LastName"   varchar(50) NOT NULL,
    "Image"      bytea       NULL,

    CONSTRAINT "PK_Person"
        PRIMARY KEY ("NationalId"),

    -- کد ملی باید دقیقاً ده رقم 0 تا 9 باشد.
    CONSTRAINT "CK_Person_NationalId_Format"
        CHECK ("NationalId" ~ '^[0123456789]{10}$'),

    CONSTRAINT "CK_Person_FirstName_NotBlank"
        CHECK (length(btrim("FirstName")) > 0),

    CONSTRAINT "CK_Person_LastName_NotBlank"
        CHECK (length(btrim("LastName")) > 0),

    -- تصویر اختیاری است، اما فایل خالی پذیرفته نمی‌شود.
    CONSTRAINT "CK_Person_Image_NonEmpty"
        CHECK ("Image" IS NULL OR octet_length("Image") > 0)
);

-- ۲. خودروها: پلاک، نوع و سال ساخت
CREATE TABLE traffic."Car"
(
    "PlateNumber"     varchar(20) NOT NULL,
    "VehicleType"     varchar(50) NOT NULL,
    "ManufactureYear" smallint    NOT NULL,

    CONSTRAINT "PK_Car"
        PRIMARY KEY ("PlateNumber"),

    CONSTRAINT "CK_Car_PlateNumber_NotBlank"
        CHECK (length(btrim("PlateNumber")) > 0),

    CONSTRAINT "CK_Car_VehicleType_NotBlank"
        CHECK (length(btrim("VehicleType")) > 0)

    -- برای سال ساخت، محدوده‌ای فراتر از نوع smallint تعریف نشده است.
);

-- ۳. تخلفات: فرد، خودرو، زمان، نوع و مبلغ
CREATE TABLE traffic."Violation"
(
    "PersonNationalId"  varchar(10)    NOT NULL,
    "PlateNumber"       varchar(20)    NOT NULL,
    -- مثل DATETIME2(3) در SQL Server، بدون منطقهٔ زمانی و با دقت میلی‌ثانیه
    "ViolationDateTime" timestamp(3) without time zone NOT NULL,
    "ViolationType"     varchar(100)   NOT NULL,
    "FineAmount"        numeric(12, 2) NOT NULL,

    -- کلید ترکیبی: هر فرد در یک خودرو نمی‌تواند در یک زمان دقیق دو تخلف داشته باشد.
    CONSTRAINT "PK_Violation"
        PRIMARY KEY ("PersonNationalId", "PlateNumber", "ViolationDateTime"),

    CONSTRAINT "CK_Violation_Type_NotBlank"
        CHECK (length(btrim("ViolationType")) > 0),

    -- مبلغ جریمه نمی‌تواند منفی باشد.
    CONSTRAINT "CK_Violation_FineAmount_NonNegative"
        CHECK ("FineAmount" >= 0),

    -- کلیدهای خارجی؛ بدون حذف یا تغییر آبشاری
    CONSTRAINT "FK_Violation_Person"
        FOREIGN KEY ("PersonNationalId")
        REFERENCES traffic."Person" ("NationalId")
        ON DELETE NO ACTION
        ON UPDATE NO ACTION,

    CONSTRAINT "FK_Violation_Car"
        FOREIGN KEY ("PlateNumber")
        REFERENCES traffic."Car" ("PlateNumber")
        ON DELETE NO ACTION
        ON UPDATE NO ACTION
);

-- ۴. ایندکس‌های کمکی برای استعلام‌ها
-- مناسب برای جست‌وجوی تخلفات فرد در بازهٔ تاریخ.
CREATE INDEX "IX_Violation_Person_DateTime"
    ON traffic."Violation" ("PersonNationalId", "ViolationDateTime")
    INCLUDE ("PlateNumber", "ViolationType", "FineAmount");

-- مناسب برای جست‌وجوی تخلفات بر اساس پلاک و فرد.
CREATE INDEX "IX_Violation_Plate_Person"
    ON traffic."Violation" ("PlateNumber", "PersonNationalId")
    INCLUDE ("ViolationDateTime", "ViolationType", "FineAmount");

COMMIT;
