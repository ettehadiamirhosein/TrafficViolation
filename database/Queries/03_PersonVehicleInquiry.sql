/*
    خواستهٔ ۳ — استعلام سوابق با کد ملی
    خروجی اول مشخصات و تصویر فرد است؛ خروجی دوم جمع جریمه و تعداد تخلف هر پلاک.
    اگر فرد ثبت شده باشد ولی تخلفی نداشته باشد، فقط خروجی اول سطر دارد.
*/

USE [TrafficViolationDB];
SET NOCOUNT ON;

DECLARE @NationalId VARCHAR(10) = '0012345678';

-- خروجی اول — مشخصات و تصویر فرد
SELECT
    p.NationalId,
    p.FirstName,
    p.LastName,
    p.[Image],
    CAST(CASE WHEN p.[Image] IS NULL THEN 0 ELSE 1 END AS BIT) AS HasImage
FROM dbo.Person AS p
WHERE p.NationalId = @NationalId;

-- خروجی دوم — تعداد و جمع جریمه به تفکیک پلاک
SELECT
    v.PlateNumber,
    SUM(v.FineAmount) AS TotalFine,
    COUNT(*) AS ViolationCount
FROM dbo.Violation AS v
WHERE v.PersonNationalId = @NationalId
GROUP BY v.PlateNumber
ORDER BY v.PlateNumber ASC;
GO
