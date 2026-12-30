/*
    راه‌اندازی پایگاه داده — ۱ از ۴: ساخت پایگاه
    اگر TrafficViolationDB از قبل وجود داشته باشد، اسکریپت متوقف می‌شود.
    این فایل فقط برای راه‌اندازی اولیه است.
*/

SET NOCOUNT ON;
GO

IF DB_ID(N'TrafficViolationDB') IS NOT NULL
BEGIN
    ;THROW 51000, N'Database [TrafficViolationDB] already exists. Stop execution and verify manually before continuing. This script never drops or modifies an existing database.', 1;
END;

CREATE DATABASE [TrafficViolationDB];
PRINT N'Database [TrafficViolationDB] created.';
GO
