/*
    نسخهٔ Supabase (PostgreSQL) — خواستهٔ ۴: استعلام با کد ملی و بازهٔ تاریخ
    تاریخ‌ها میلادی‌اند. شرط «کمتر از روز بعد از پایان» همهٔ ساعات روز پایان را پوشش می‌دهد.
    برای تغییر تاریخ نمونه، مقدار را در بخش کنترل ترتیب و هر دو شرط SELECT یکسان تغییر دهید.
*/

-- ۱. بررسی ترتیب تاریخ‌ها
DO $$
DECLARE
    v_from_date date := DATE '2026-12-01';
    v_to_date   date := DATE '2026-12-10';
BEGIN
    IF v_from_date > v_to_date THEN
        RAISE EXCEPTION '@FromDate must be less than or equal to @ToDate.';
    END IF;
END $$;

-- ۲. نمایش تخلفات در بازهٔ تعیین‌شده
SELECT
    v."PersonNationalId",
    p."FirstName",
    p."LastName",
    v."PlateNumber",
    c."VehicleType",
    c."ManufactureYear",
    v."ViolationDateTime",
    v."ViolationType",
    v."FineAmount"
FROM traffic."Violation" AS v
INNER JOIN traffic."Person" AS p
    ON p."NationalId" = v."PersonNationalId"
INNER JOIN traffic."Car" AS c
    ON c."PlateNumber" = v."PlateNumber"
WHERE v."PersonNationalId" = '0012345678'
  AND v."ViolationDateTime" >= DATE '2026-12-01'
  AND v."ViolationDateTime" < DATE '2026-12-10' + 1
ORDER BY v."ViolationDateTime" DESC, v."PlateNumber" ASC;
