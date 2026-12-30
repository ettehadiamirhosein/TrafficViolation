using Npgsql;

namespace TrafficViolation.Supabase.Infrastructure.Data;

public static class DatabaseErrorHelper
{
    public static bool IsDuplicateKey(NpgsqlException exception) =>
        FindPostgresException(exception)?.SqlState == PostgresErrorCodes.UniqueViolation;

    public static string GetFriendlyMessage(
        NpgsqlException exception,
        string? duplicateMessage = null,
        string? fallbackMessage = null)
    {
        var postgresException = FindPostgresException(exception);

        if (postgresException is null)
        {
            return "اتصال به پایگاه داده برقرار نشد. لطفاً وضعیت Supabase را بررسی کنید.";
        }

        switch (postgresException.SqlState)
        {
            case PostgresErrorCodes.UniqueViolation:
                return duplicateMessage ?? "رکوردی با این مشخصات از قبل در سامانه ثبت شده است.";

            case PostgresErrorCodes.ForeignKeyViolation:
                if (ContainsConstraint(postgresException, "FK_Violation_Person"))
                {
                    return "شخص انتخاب‌شده در سامانه ثبت نشده است.";
                }

                if (ContainsConstraint(postgresException, "FK_Violation_Car"))
                {
                    return "خودرو انتخاب‌شده در سامانه ثبت نشده است.";
                }

                return "اطلاعات واردشده با محدودیت‌های اعتبارسنجی پایگاه داده سازگار نیست.";

            case PostgresErrorCodes.NotNullViolation:
                return "وارد کردن تمام فیلدهای الزامی ضروری است.";

            case PostgresErrorCodes.StringDataRightTruncation:
                return "طول یکی از مقادیر واردشده بیشتر از حد مجاز است.";

            case PostgresErrorCodes.NumericValueOutOfRange:
                return "مقدار عددی واردشده خارج از محدوده مجاز پایگاه داده است.";

            case PostgresErrorCodes.CheckViolation:
                return "اطلاعات واردشده با محدودیت‌های اعتبارسنجی پایگاه داده سازگار نیست.";
        }

        if (IsConnectionFailure(postgresException.SqlState))
        {
            return "اتصال به پایگاه داده برقرار نشد. لطفاً وضعیت Supabase را بررسی کنید.";
        }

        return fallbackMessage ?? "خطایی در پردازش درخواست در پایگاه داده رخ داد. لطفاً دوباره تلاش کنید.";
    }

    private static PostgresException? FindPostgresException(NpgsqlException exception)
    {
        if (exception is PostgresException postgresException)
        {
            return postgresException;
        }

        if (exception.InnerException is PostgresException innerPostgresException)
        {
            return innerPostgresException;
        }

        if (exception.InnerException is NpgsqlException innerNpgsqlException)
        {
            return FindPostgresException(innerNpgsqlException);
        }

        return null;
    }

    private static bool ContainsConstraint(PostgresException exception, string constraintName) =>
        string.Equals(exception.ConstraintName, constraintName, StringComparison.OrdinalIgnoreCase) ||
        exception.MessageText.Contains(constraintName, StringComparison.OrdinalIgnoreCase);

    private static bool IsConnectionFailure(string? sqlState) =>
        sqlState is not null &&
        (sqlState.StartsWith("08", StringComparison.Ordinal) ||
         sqlState is "28000" or "28P01" or "3D000" or "57P03");
}
