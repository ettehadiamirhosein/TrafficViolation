/*
    خواستهٔ ۲ — ویرایش اطلاعات با کلید اصلی
    کلید اصلی فقط برای یافتن رکورد است و تغییر داده نمی‌شود.
    این فایل نمونهٔ اجرای دستی است؛ اجرای آن داده‌های موجود را تغییر می‌دهد.
*/

-- بخش الف — ویرایش مشخصات فرد
USE [TrafficViolationDB];
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @NationalId VARCHAR(10)    = '0012345678';
DECLARE @FirstName  NVARCHAR(50)   = N'علی';
DECLARE @LastName   NVARCHAR(50)   = N'رضایی';
DECLARE @Image      VARBINARY(MAX) = 0x47494638396101000100800000000000FFFFFF2C00000000010001000002014C003B;

BEGIN TRY
    BEGIN TRANSACTION;

    UPDATE dbo.Person
    SET
        FirstName = @FirstName,
        LastName  = @LastName,
        [Image]   = @Image
    WHERE NationalId = @NationalId;

    IF @@ROWCOUNT = 0
    BEGIN
        ;THROW 51001, N'Person not found for the supplied NationalId.', 1;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    ;THROW;
END CATCH;

-- نمایش نتیجهٔ ویرایش فرد
SELECT
    p.NationalId,
    p.FirstName,
    p.LastName,
    CAST(CASE WHEN p.[Image] IS NULL THEN 0 ELSE 1 END AS BIT) AS HasImage,
    DATALENGTH(p.[Image]) AS ImageByteLength
FROM dbo.Person AS p
WHERE p.NationalId = @NationalId;
GO

-- بخش ب — ویرایش نوع و سال ساخت خودرو
USE [TrafficViolationDB];
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @PlateNumber     NVARCHAR(20) = N'12ب345-67';
DECLARE @VehicleType     NVARCHAR(50) = N'پژو 207';
DECLARE @ManufactureYear SMALLINT     = 2019;

BEGIN TRY
    BEGIN TRANSACTION;

    UPDATE dbo.Car
    SET
        VehicleType     = @VehicleType,
        ManufactureYear = @ManufactureYear
    WHERE PlateNumber = @PlateNumber;

    IF @@ROWCOUNT = 0
    BEGIN
        ;THROW 51002, N'Car not found for the supplied PlateNumber.', 1;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    ;THROW;
END CATCH;

-- نمایش نتیجهٔ ویرایش خودرو
SELECT
    c.PlateNumber,
    c.VehicleType,
    c.ManufactureYear
FROM dbo.Car AS c
WHERE c.PlateNumber = @PlateNumber;
GO

-- بخش ج — ویرایش نوع و مبلغ تخلف با کلید سه‌جزئی
USE [TrafficViolationDB];
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @PersonNationalId  VARCHAR(10)    = '0012345678';
DECLARE @ViolationPlate    NVARCHAR(20)   = N'12ب345-67';
DECLARE @ViolationDateTime DATETIME2(3)   = '2026-11-05T08:15:30.000';
DECLARE @ViolationType     NVARCHAR(100)  = N'سرعت غیرمجاز';
DECLARE @FineAmount        DECIMAL(12, 2) = 2700000.00;

BEGIN TRY
    BEGIN TRANSACTION;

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

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    ;THROW;
END CATCH;

-- نمایش نتیجهٔ ویرایش تخلف
SELECT
    v.PersonNationalId,
    v.PlateNumber,
    v.ViolationDateTime,
    v.ViolationType,
    v.FineAmount
FROM dbo.Violation AS v
WHERE v.PersonNationalId  = @PersonNationalId
  AND v.PlateNumber       = @ViolationPlate
  AND v.ViolationDateTime = @ViolationDateTime;
GO
