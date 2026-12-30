/*
    خواستهٔ ۴ — استعلام با کد ملی و بازهٔ تاریخ
    تاریخ‌ها میلادی‌اند. شرط «کمتر از روز بعد از پایان» همهٔ ساعات روز پایان را پوشش می‌دهد.
*/

USE [TrafficViolationDB];
SET NOCOUNT ON;

DECLARE @NationalId VARCHAR(10) = '0012345678';
DECLARE @FromDate   DATE        = '2026-12-01';
DECLARE @ToDate     DATE        = '2026-12-10';

-- ۱. بررسی ترتیب تاریخ‌ها
IF @FromDate > @ToDate
BEGIN
    ;THROW 51010, N'@FromDate must be less than or equal to @ToDate.', 1;
END;

-- ۲. نمایش تخلفات در بازهٔ تعیین‌شده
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
GO
