/*
    راه‌اندازی پایگاه داده — ۲ از ۴: تعریف جدول‌ها
    جدول‌های فرد، خودرو و تخلف در این فایل ساخته می‌شوند.
    کلیدها و محدودیت‌ها در فایل بعدی اضافه می‌شوند.
*/

USE [TrafficViolationDB];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

-- ۱. افراد: کد ملی، نام، نام خانوادگی و تصویر
CREATE TABLE dbo.Person
(
    NationalId VARCHAR(10)    NOT NULL,
    FirstName  NVARCHAR(50)   NOT NULL,
    LastName   NVARCHAR(50)   NOT NULL,
    [Image]    VARBINARY(MAX) NULL
);

-- ۲. خودروها: پلاک، نوع و سال ساخت
CREATE TABLE dbo.Car
(
    PlateNumber     NVARCHAR(20) NOT NULL,
    VehicleType     NVARCHAR(50) NOT NULL,
    ManufactureYear SMALLINT     NOT NULL
);

-- ۳. تخلفات: فرد، خودرو، زمان، نوع و مبلغ
CREATE TABLE dbo.Violation
(
    PersonNationalId  VARCHAR(10)    NOT NULL,
    PlateNumber       NVARCHAR(20)   NOT NULL,
    ViolationDateTime DATETIME2(3)   NOT NULL,
    ViolationType     NVARCHAR(100)  NOT NULL,
    FineAmount        DECIMAL(12, 2) NOT NULL
);

COMMIT TRANSACTION;
GO
