/*
    راه‌اندازی پایگاه داده — ۳ از ۴: کلیدها، محدودیت‌ها و ایندکس‌ها
    هر تخلف باید به یک فرد و یک خودرو که قبلاً ثبت شده‌اند اشاره کند.
    کلید ترکیبی تخلف از کد ملی، پلاک و تاریخ و ساعت تشکیل شده است.
*/

USE [TrafficViolationDB];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

-- ۱. کلیدهای اصلی

ALTER TABLE dbo.Person
    ADD CONSTRAINT PK_Person
        PRIMARY KEY CLUSTERED (NationalId);

ALTER TABLE dbo.Car
    ADD CONSTRAINT PK_Car
        PRIMARY KEY CLUSTERED (PlateNumber);

ALTER TABLE dbo.Violation
    ADD CONSTRAINT PK_Violation
        PRIMARY KEY CLUSTERED
        (
            PersonNationalId,
            PlateNumber,
            ViolationDateTime
        );

-- ۲. محدودیت‌های کنترل داده

-- کد ملی باید دقیقاً ده رقم 0 تا 9 باشد.
ALTER TABLE dbo.Person
    ADD CONSTRAINT CK_Person_NationalId_Format
        CHECK ((NationalId COLLATE Latin1_General_100_BIN2)
               LIKE '[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]');

ALTER TABLE dbo.Person
    ADD CONSTRAINT CK_Person_FirstName_NotBlank
        CHECK (LEN(LTRIM(RTRIM(FirstName))) > 0);

ALTER TABLE dbo.Person
    ADD CONSTRAINT CK_Person_LastName_NotBlank
        CHECK (LEN(LTRIM(RTRIM(LastName))) > 0);

-- تصویر اختیاری است، اما فایل خالی پذیرفته نمی‌شود.
ALTER TABLE dbo.Person
    ADD CONSTRAINT CK_Person_Image_NonEmpty
        CHECK ([Image] IS NULL OR DATALENGTH([Image]) > 0);

ALTER TABLE dbo.Car
    ADD CONSTRAINT CK_Car_PlateNumber_NotBlank
        CHECK (LEN(LTRIM(RTRIM(PlateNumber))) > 0);

ALTER TABLE dbo.Car
    ADD CONSTRAINT CK_Car_VehicleType_NotBlank
        CHECK (LEN(LTRIM(RTRIM(VehicleType))) > 0);

-- برای سال ساخت، محدوده‌ای فراتر از نوع SMALLINT تعریف نشده است.

ALTER TABLE dbo.Violation
    ADD CONSTRAINT CK_Violation_Type_NotBlank
        CHECK (LEN(LTRIM(RTRIM(ViolationType))) > 0);

-- مبلغ جریمه نمی‌تواند منفی باشد.
ALTER TABLE dbo.Violation
    ADD CONSTRAINT CK_Violation_FineAmount_NonNegative
        CHECK (FineAmount >= 0);

-- ۳. کلیدهای خارجی؛ بدون حذف یا تغییر آبشاری

ALTER TABLE dbo.Violation WITH CHECK
    ADD CONSTRAINT FK_Violation_Person
        FOREIGN KEY (PersonNationalId)
        REFERENCES dbo.Person (NationalId)
        ON DELETE NO ACTION
        ON UPDATE NO ACTION;

ALTER TABLE dbo.Violation WITH CHECK
    ADD CONSTRAINT FK_Violation_Car
        FOREIGN KEY (PlateNumber)
        REFERENCES dbo.Car (PlateNumber)
        ON DELETE NO ACTION
        ON UPDATE NO ACTION;

-- ۴. ایندکس‌های کمکی برای استعلام

-- مناسب برای جست‌وجوی تخلفات فرد در بازهٔ تاریخ.
CREATE NONCLUSTERED INDEX IX_Violation_Person_DateTime
    ON dbo.Violation (PersonNationalId, ViolationDateTime)
    INCLUDE (PlateNumber, ViolationType, FineAmount);

-- مناسب برای جست‌وجوی تخلفات بر اساس پلاک و فرد.
CREATE NONCLUSTERED INDEX IX_Violation_Plate_Person
    ON dbo.Violation (PlateNumber, PersonNationalId)
    INCLUDE (ViolationDateTime, ViolationType, FineAmount);

COMMIT TRANSACTION;
GO
