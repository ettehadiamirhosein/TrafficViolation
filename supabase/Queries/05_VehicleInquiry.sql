/*
    نسخهٔ Supabase (PostgreSQL) — خواستهٔ ۵: استعلام سوابق با شمارهٔ پلاک
    خروجی اول مشخصات خودرو است؛ خروجی دوم تعداد و جمع جریمهٔ هر فرد برای همین پلاک.
*/

-- خروجی اول — اطلاعات خودرو
WITH params AS
(
    SELECT '12ب345-67'::varchar(20) AS "PlateNumber"
)
SELECT
    c."PlateNumber",
    c."VehicleType",
    c."ManufactureYear"
FROM traffic."Car" AS c
INNER JOIN params AS q
    ON c."PlateNumber" = q."PlateNumber";

-- خروجی دوم — تعداد و جمع جریمه به تفکیک فرد
WITH params AS
(
    SELECT '12ب345-67'::varchar(20) AS "PlateNumber"
)
SELECT
    p."NationalId",
    p."FirstName",
    p."LastName",
    SUM(v."FineAmount") AS "TotalFine",
    COUNT(*)::integer AS "ViolationCount"
FROM traffic."Violation" AS v
INNER JOIN traffic."Person" AS p
    ON p."NationalId" = v."PersonNationalId"
INNER JOIN params AS q
    ON v."PlateNumber" = q."PlateNumber"
GROUP BY p."NationalId", p."FirstName", p."LastName"
ORDER BY "TotalFine" DESC, p."LastName" ASC, p."FirstName" ASC;
