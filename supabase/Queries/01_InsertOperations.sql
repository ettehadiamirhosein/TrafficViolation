/*
    نسخهٔ Supabase (PostgreSQL) — خواستهٔ ۱: ثبت فرد، خودرو و تخلف
    سه بخش مستقل‌اند؛ هر بخش را جداگانه در SQL Editor اجرا کنید.
    قبل از اجرای دستی مقادیر نمونه را بررسی کنید؛ اجرای این فایل داده اضافه می‌کند.
*/

-- بخش الف — ثبت فرد
BEGIN;

INSERT INTO traffic."Person" ("NationalId", "FirstName", "LastName", "Image")
VALUES ('0056789012', 'زهرا', 'محمدی', NULL);

COMMIT;

SELECT
    '0056789012'::varchar(10) AS "RegisteredNationalId",
    'زهرا'::varchar(50) AS "FirstName",
    'محمدی'::varchar(50) AS "LastName";

-- بخش ب — ثبت خودرو
BEGIN;

INSERT INTO traffic."Car" ("PlateNumber", "VehicleType", "ManufactureYear")
VALUES ('91س234-56', 'کوییک', 2022);

COMMIT;

SELECT
    '91س234-56'::varchar(20) AS "RegisteredPlateNumber",
    'کوییک'::varchar(50) AS "VehicleType",
    2022::smallint AS "ManufactureYear";

-- بخش ج — ثبت تخلف برای فرد و خودروی موجود
-- فرد 0045678901 و خودروی 34ه567-89 از داده‌های نمونه هستند.
BEGIN;

INSERT INTO traffic."Violation"
(
    "PersonNationalId",
    "PlateNumber",
    "ViolationDateTime",
    "ViolationType",
    "FineAmount"
)
VALUES
(
    '0045678901',
    '34ه567-89',
    timestamp(3) '2026-12-22 10:30:00.000',
    'سرعت غیرمجاز',
    2000000.00
);

COMMIT;

SELECT
    '0045678901'::varchar(10) AS "RegisteredPersonNationalId",
    '34ه567-89'::varchar(20) AS "RegisteredPlateNumber",
    timestamp(3) '2026-12-22 10:30:00.000' AS "RegisteredViolationDateTime";
