using System.Globalization;
using System.Text.RegularExpressions;

namespace TrafficViolation.Supabase.Infrastructure.Validation;

public static class InputValidation
{
    private const decimal MaxFineAmount = 9999999999.99m;
    private const int FineAmountMaxScale = 2;

    private static readonly Regex FineAmountPattern = new(
        @"^\d{1,10}(\.\d{1,2})?$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly string[] DateTimeLocalFormats =
    {
        "yyyy-MM-ddTHH:mm",
        "yyyy-MM-ddTHH:mm:ss",
        "yyyy-MM-ddTHH:mm:ss.f",
        "yyyy-MM-ddTHH:mm:ss.ff",
        "yyyy-MM-ddTHH:mm:ss.fff"
    };

    public static string CleanText(string? value) => (value ?? string.Empty).Trim();

    public static string NormalizeDigits(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var characters = value.ToCharArray();

        for (var index = 0; index < characters.Length; index++)
        {
            var character = characters[index];

            if (character is >= '۰' and <= '۹')
            {
                characters[index] = (char)('0' + (character - '۰'));
            }
            else if (character is >= '٠' and <= '٩')
            {
                characters[index] = (char)('0' + (character - '٠'));
            }
        }

        return new string(characters);
    }

    public static string CleanNationalId(string? value) =>
        NormalizeDigits(value).Trim();

    public static bool IsValidNationalId(string? value)
    {
        if (value is null || value.Length != 10)
        {
            return false;
        }

        foreach (var character in value)
        {
            if (character is < '0' or > '9')
            {
                return false;
            }
        }

        return true;
    }

    public static bool IsValidRequiredText(string? value, int maxLength) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= maxLength;

    public static bool TryParseManufactureYear(string? input, out short year)
    {
        year = 0;
        var normalized = NormalizeDigits(input).Trim();

        if (normalized.Length == 0)
        {
            return false;
        }

        return short.TryParse(
            normalized,
            NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture,
            out year);
    }

    public static bool TryParseFineAmount(string? input, out decimal amount)
    {
        amount = 0;
        var normalized = NormalizeDigits(input)
            .Trim()
            .Replace('٫', '.');

        if (!FineAmountPattern.IsMatch(normalized))
        {
            return false;
        }

        if (!decimal.TryParse(
                normalized,
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out amount))
        {
            return false;
        }

        return amount >= 0m && amount <= MaxFineAmount && GetScale(amount) <= FineAmountMaxScale;
    }

    public static bool TryParseDateTimeLocal(string? input, out DateTime value)
    {
        value = default;
        var normalized = NormalizeDigits(input).Trim();

        if (normalized.Length == 0)
        {
            return false;
        }

        if (!DateTime.TryParseExact(
                normalized,
                DateTimeLocalFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out value))
        {
            return false;
        }

        value = new DateTime(
            value.Ticks - (value.Ticks % TimeSpan.TicksPerMillisecond),
            DateTimeKind.Unspecified);

        return true;
    }

    public static bool TryParseIsoDate(string? input, out DateOnly value)
    {
        var normalized = NormalizeDigits(input).Trim();

        return DateOnly.TryParseExact(
            normalized,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out value);
    }

    public static string FormatDateTimeLocal(DateTime value) =>
        value.ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture);

    public static string FormatDateTimeDisplay(DateTime value) =>
        value.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);

    public static string FormatDate(DateOnly value) =>
        value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string FormatFineAmount(decimal value) =>
        value.ToString("N2", CultureInfo.InvariantCulture);

    public static string FormatFineAmountInput(decimal value) =>
        value.ToString("0.00", CultureInfo.InvariantCulture);

    public static bool IsSupportedEndDate(DateOnly value) =>
        !(value.Year == 9999 && value.Month == 12 && value.Day == 31);

    private static int GetScale(decimal value) =>
        (decimal.GetBits(value)[3] >> 16) & 0x7F;
}
