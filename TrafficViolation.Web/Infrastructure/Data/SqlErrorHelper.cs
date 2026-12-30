using Microsoft.Data.SqlClient;

namespace TrafficViolation.Web.Infrastructure.Data;

public static class SqlErrorHelper
{
    public static bool IsDuplicateKey(SqlException exception) =>
        exception.Number is 2627 or 2601;

    public static string GetFriendlyMessage(
        SqlException exception,
        string? duplicateMessage = null,
        string? fallbackMessage = null)
    {
        if (IsDuplicateKey(exception))
        {
            return duplicateMessage ?? "رکوردی با این مشخصات از قبل در سامانه ثبت شده است.";
        }

        switch (exception.Number)
        {
            case 547:
                if (exception.Message.Contains("FK_Violation_Person", StringComparison.OrdinalIgnoreCase))
                {
                    return "شخص انتخاب‌شده در سامانه ثبت نشده است.";
                }

                if (exception.Message.Contains("FK_Violation_Car", StringComparison.OrdinalIgnoreCase))
                {
                    return "خودرو انتخاب‌شده در سامانه ثبت نشده است.";
                }

                return "اطلاعات واردشده با محدودیت‌های اعتبارسنجی پایگاه داده سازگار نیست.";

            case 515:
                return "وارد کردن تمام فیلدهای الزامی ضروری است.";

            case 2628:
            case 8152:
                return "طول یکی از مقادیر واردشده بیشتر از حد مجاز است.";

            case 8115:
                return "مقدار عددی واردشده خارج از محدوده مجاز پایگاه داده است.";

            case -1:
            case 2:
            case 53:
            case 121:
            case 233:
            case 4060:
            case 10053:
            case 10054:
            case 10060:
            case 10061:
            case 18452:
            case 18456:
                return "اتصال به پایگاه داده برقرار نشد. لطفاً وضعیت SQL Server را بررسی کنید.";

            default:
                return fallbackMessage ?? "خطایی در پردازش درخواست در پایگاه داده رخ داد. لطفاً دوباره تلاش کنید.";
        }
    }
}
