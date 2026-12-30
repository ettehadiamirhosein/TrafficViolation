namespace TrafficViolation.Supabase.Infrastructure.Images;

public static class ImageUploadValidator
{
    public const long MaxFileSizeBytes = 2 * 1024 * 1024;

    public static async Task<ImageUploadValidationResult> ValidateAsync(
        IFormFile? file,
        CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
        {
            return ImageUploadValidationResult.Empty;
        }

        if (file.Length > MaxFileSizeBytes)
        {
            return ImageUploadValidationResult.Failure(
                "حجم فایل تصویر نباید بیشتر از ۲ مگابایت باشد.");
        }

        using var memoryStream = new MemoryStream((int)file.Length);
        await file.CopyToAsync(memoryStream, cancellationToken);
        var bytes = memoryStream.ToArray();
        var mimeType = DetectMimeType(bytes);

        if (mimeType is null)
        {
            return ImageUploadValidationResult.Failure(
                "فقط تصاویر JPEG، PNG و GIF مجاز هستند و محتوای فایل باید با فرمت تصویر معتبر مطابقت داشته باشد.");
        }

        return new ImageUploadValidationResult(true, bytes, mimeType, null);
    }

    public static string? DetectMimeType(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 3 &&
            bytes[0] == 0xFF &&
            bytes[1] == 0xD8 &&
            bytes[2] == 0xFF)
        {
            return "image/jpeg";
        }

        if (bytes.Length >= 8 &&
            bytes[0] == 0x89 &&
            bytes[1] == 0x50 &&
            bytes[2] == 0x4E &&
            bytes[3] == 0x47 &&
            bytes[4] == 0x0D &&
            bytes[5] == 0x0A &&
            bytes[6] == 0x1A &&
            bytes[7] == 0x0A)
        {
            return "image/png";
        }

        if (StartsWithAscii(bytes, "GIF87a") || StartsWithAscii(bytes, "GIF89a"))
        {
            return "image/gif";
        }

        return null;
    }

    private static bool StartsWithAscii(ReadOnlySpan<byte> bytes, string ascii)
    {
        if (bytes.Length < ascii.Length)
        {
            return false;
        }

        for (var index = 0; index < ascii.Length; index++)
        {
            if (bytes[index] != (byte)ascii[index])
            {
                return false;
            }
        }

        return true;
    }
}

public sealed record ImageUploadValidationResult(
    bool IsValid,
    byte[]? Bytes,
    string? MimeType,
    string? ErrorMessage)
{
    public static ImageUploadValidationResult Empty { get; } =
        new(true, null, null, null);

    public static ImageUploadValidationResult Failure(string message) =>
        new(false, null, null, message);
}
