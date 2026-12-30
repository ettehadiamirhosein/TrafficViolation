/*
    نسخهٔ Supabase (PostgreSQL) — خواستهٔ ۳: استعلام سوابق با کد ملی
    خروجی اول مشخصات و تصویر فرد است؛ خروجی دوم جمع جریمه و تعداد تخلف هر پلاک.
    اگر فرد ثبت شده باشد ولی تخلفی نداشته باشد، فقط خروجی اول سطر دارد.
*/

-- خروجی اول — مشخصات و تصویر فرد
WITH params AS
(
    SELECT '0012345678'::varchar(10) AS "NationalId"
)
SELECT
    p."NationalId",
    p."FirstName",
    p."LastName",
    p."Image",
    (p."Image" IS NOT NULL) AS "HasImage"
FROM traffic."Person" AS p
INNER JOIN params AS q
    ON p."NationalId" = q."NationalId";

-- خروجی دوم — تعداد و جمع جریمه به تفکیک پلاک
WITH params AS
(
    SELECT '0012345678'::varchar(10) AS "NationalId"
)
SELECT
    v."PlateNumber",
    SUM(v."FineAmount") AS "TotalFine",
    COUNT(*)::integer AS "ViolationCount"
FROM traffic."Violation" AS v
INNER JOIN params AS q
    ON v."PersonNationalId" = q."NationalId"
GROUP BY v."PlateNumber"
ORDER BY v."PlateNumber" ASC;
