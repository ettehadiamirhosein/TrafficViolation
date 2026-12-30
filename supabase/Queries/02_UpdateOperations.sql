/*
    نسخهٔ Supabase (PostgreSQL) — خواستهٔ ۲: ویرایش اطلاعات با کلید اصلی
    کلید اصلی فقط برای یافتن رکورد است و تغییر داده نمی‌شود.
    این فایل نمونهٔ اجرای دستی است؛ اجرای آن داده‌های موجود را تغییر می‌دهد.
*/

-- بخش الف — ویرایش مشخصات فرد
BEGIN;

DO $$
DECLARE
    v_national_id varchar(10) := '0012345678';
    v_first_name  varchar(50) := 'علی';
    v_last_name   varchar(50) := 'رضایی';
    v_image       bytea := decode('47494638396101000100800000000000FFFFFF2C00000000010001000002014C003B', 'hex');
BEGIN
    UPDATE traffic."Person"
    SET
        "FirstName" = v_first_name,
        "LastName"  = v_last_name,
        "Image"     = v_image
    WHERE "NationalId" = v_national_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Person not found for the supplied NationalId.';
    END IF;
END $$;

COMMIT;

-- نمایش نتیجهٔ ویرایش فرد
SELECT
    p."NationalId",
    p."FirstName",
    p."LastName",
    (p."Image" IS NOT NULL) AS "HasImage",
    octet_length(p."Image") AS "ImageByteLength"
FROM traffic."Person" AS p
WHERE p."NationalId" = '0012345678';

-- بخش ب — ویرایش نوع و سال ساخت خودرو
BEGIN;

DO $$
DECLARE
    v_plate_number     varchar(20) := '12ب345-67';
    v_vehicle_type     varchar(50) := 'پژو 207';
    v_manufacture_year smallint    := 2019;
BEGIN
    UPDATE traffic."Car"
    SET
        "VehicleType"     = v_vehicle_type,
        "ManufactureYear" = v_manufacture_year
    WHERE "PlateNumber" = v_plate_number;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Car not found for the supplied PlateNumber.';
    END IF;
END $$;

COMMIT;

-- نمایش نتیجهٔ ویرایش خودرو
SELECT
    c."PlateNumber",
    c."VehicleType",
    c."ManufactureYear"
FROM traffic."Car" AS c
WHERE c."PlateNumber" = '12ب345-67';

-- بخش ج — ویرایش نوع و مبلغ تخلف با کلید سه‌جزئی
BEGIN;

DO $$
DECLARE
    v_national_id  varchar(10)    := '0012345678';
    v_plate_number varchar(20)    := '12ب345-67';
    v_datetime     timestamp(3)   := timestamp(3) '2026-11-05 08:15:30.000';
    v_type         varchar(100)   := 'سرعت غیرمجاز';
    v_fine_amount  numeric(12, 2) := 2700000.00;
BEGIN
    UPDATE traffic."Violation"
    SET
        "ViolationType" = v_type,
        "FineAmount"    = v_fine_amount
    WHERE "PersonNationalId"  = v_national_id
      AND "PlateNumber"       = v_plate_number
      AND "ViolationDateTime" = v_datetime;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Violation not found for the supplied composite primary key.';
    END IF;
END $$;

COMMIT;

-- نمایش نتیجهٔ ویرایش تخلف
SELECT
    v."PersonNationalId",
    v."PlateNumber",
    v."ViolationDateTime",
    v."ViolationType",
    v."FineAmount"
FROM traffic."Violation" AS v
WHERE v."PersonNationalId"  = '0012345678'
  AND v."PlateNumber"       = '12ب345-67'
  AND v."ViolationDateTime" = timestamp(3) '2026-11-05 08:15:30.000';
