/*
    خواستهٔ ۵ — استعلام سوابق با شمارهٔ پلاک
    خروجی اول مشخصات خودرو است؛ خروجی دوم تعداد و جمع جریمهٔ هر فرد برای همین پلاک.
*/

USE [TrafficViolationDB];
SET NOCOUNT ON;

DECLARE @PlateNumber NVARCHAR(20) = N'12ب345-67';

-- خروجی اول — اطلاعات خودرو
SELECT
    c.PlateNumber,
    c.VehicleType,
    c.ManufactureYear
FROM dbo.Car AS c
WHERE c.PlateNumber = @PlateNumber;

-- خروجی دوم — تعداد و جمع جریمه به تفکیک فرد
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
GO
