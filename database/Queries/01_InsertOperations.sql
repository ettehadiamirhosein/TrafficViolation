/*
    خواستهٔ ۱ — ثبت فرد، خودرو و تخلف
    سه بخش مستقل‌اند؛ هر بخش پارامترهای نمونه و تراکنش خودش را دارد.
    قبل از اجرای دستی پارامترها را بررسی کنید؛ اجرای این فایل داده اضافه می‌کند.
*/

-- بخش الف — ثبت فرد
USE [TrafficViolationDB];
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @NationalId VARCHAR(10)    = '0056789012';
DECLARE @FirstName  NVARCHAR(50)   = N'زهرا';
DECLARE @LastName   NVARCHAR(50)   = N'محمدی';
DECLARE @Image      VARBINARY(MAX) = NULL;

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO dbo.Person
    (
        NationalId,
        FirstName,
        LastName,
        [Image]
    )
    VALUES
    (
        @NationalId,
        @FirstName,
        @LastName,
        @Image
    );

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    ;THROW;
END CATCH;

SELECT
    @NationalId AS RegisteredNationalId,
    @FirstName AS FirstName,
    @LastName AS LastName;
GO

-- بخش ب — ثبت خودرو
USE [TrafficViolationDB];
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @PlateNumber     NVARCHAR(20) = N'91س234-56';
DECLARE @VehicleType     NVARCHAR(50) = N'کوییک';
DECLARE @ManufactureYear SMALLINT     = 2022;

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO dbo.Car
    (
        PlateNumber,
        VehicleType,
        ManufactureYear
    )
    VALUES
    (
        @PlateNumber,
        @VehicleType,
        @ManufactureYear
    );

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    ;THROW;
END CATCH;

SELECT
    @PlateNumber AS RegisteredPlateNumber,
    @VehicleType AS VehicleType,
    @ManufactureYear AS ManufactureYear;
GO

-- بخش ج — ثبت تخلف برای فرد و خودروی موجود
USE [TrafficViolationDB];
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @PersonNationalId  VARCHAR(10)    = '0045678901';
DECLARE @PlateNumber       NVARCHAR(20)   = N'34ه567-89';
DECLARE @ViolationDateTime DATETIME2(3)   = '2026-12-22T10:30:00.000';
DECLARE @ViolationType     NVARCHAR(100)  = N'سرعت غیرمجاز';
DECLARE @FineAmount        DECIMAL(12, 2) = 2000000.00;

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO dbo.Violation
    (
        PersonNationalId,
        PlateNumber,
        ViolationDateTime,
        ViolationType,
        FineAmount
    )
    VALUES
    (
        @PersonNationalId,
        @PlateNumber,
        @ViolationDateTime,
        @ViolationType,
        @FineAmount
    );

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    ;THROW;
END CATCH;

SELECT
    @PersonNationalId AS RegisteredPersonNationalId,
    @PlateNumber AS RegisteredPlateNumber,
    @ViolationDateTime AS RegisteredViolationDateTime;
GO
