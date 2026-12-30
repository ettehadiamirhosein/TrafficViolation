using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;
using TrafficViolation.Supabase.Infrastructure.Data;
using TrafficViolation.Supabase.Infrastructure.Images;
using TrafficViolation.Supabase.Infrastructure.Validation;
using TrafficViolation.Supabase.Models;

namespace TrafficViolation.Supabase.Pages;

public class PeopleModel : PageModel
{
    private readonly PersonRepository _personRepository;
    private readonly ILogger<PeopleModel> _logger;

    public PeopleModel(PersonRepository personRepository, ILogger<PeopleModel> logger)
    {
        _personRepository = personRepository;
        _logger = logger;
    }

    [BindProperty]
    public PersonRegisterInput RegisterInput { get; set; } = new();

    [BindProperty]
    public PersonEditInput EditInput { get; set; } = new();

    [TempData]
    public string? SuccessMessage { get; set; }

    public List<string> Errors { get; } = new();

    public string? SearchedNationalId { get; private set; }

    public Person? FoundPerson { get; private set; }

    public string? PersonImageDataUrl { get; private set; }

    public async Task OnGetAsync(string? nationalId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(nationalId))
        {
            return;
        }

        var normalizedNationalId = InputValidation.CleanNationalId(nationalId);
        SearchedNationalId = normalizedNationalId;

        if (!InputValidation.IsValidNationalId(normalizedNationalId))
        {
            Errors.Add("کد ملی باید دقیقاً ۱۰ رقم (۰ تا ۹) باشد.");
            return;
        }

        try
        {
            await LoadFoundPersonAsync(normalizedNationalId, cancellationToken, populateEditForm: true);
        }
        catch (NpgsqlException exception)
        {
            _logger.LogError(exception, "Failed to search for a person.");
            Errors.Add(DatabaseErrorHelper.GetFriendlyMessage(
                exception,
                fallbackMessage: "خطایی در دریافت اطلاعات شخص رخ داد. لطفاً دوباره تلاش کنید."));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected error while searching for a person.");
            Errors.Add("خطایی در دریافت اطلاعات شخص رخ داد. لطفاً دوباره تلاش کنید.");
        }
    }

    public async Task<IActionResult> OnPostRegisterAsync(CancellationToken cancellationToken)
    {
        RegisterInput.NationalId = InputValidation.CleanNationalId(RegisterInput.NationalId);
        RegisterInput.FirstName = InputValidation.CleanText(RegisterInput.FirstName);
        RegisterInput.LastName = InputValidation.CleanText(RegisterInput.LastName);

        ValidateNationalId(RegisterInput.NationalId);
        ValidateName(RegisterInput.FirstName, "نام");
        ValidateName(RegisterInput.LastName, "نام خانوادگی");

        var imageResult = await ValidateImageAsync(RegisterInput.ImageFile, cancellationToken);

        if (Errors.Count > 0)
        {
            return Page();
        }

        try
        {
            await _personRepository.AddAsync(
                new Person
                {
                    NationalId = RegisterInput.NationalId!,
                    FirstName = RegisterInput.FirstName,
                    LastName = RegisterInput.LastName,
                    Image = imageResult.Bytes
                },
                cancellationToken: cancellationToken);

            SuccessMessage = "شخص جدید با موفقیت ثبت شد.";
            return RedirectToPage(new { nationalId = RegisterInput.NationalId });
        }
        catch (NpgsqlException exception)
        {
            _logger.LogError(exception, "Failed to register a person.");
            Errors.Add(DatabaseErrorHelper.GetFriendlyMessage(
                exception,
                duplicateMessage: "شخصی با این کد ملی از قبل در سامانه ثبت شده است.",
                fallbackMessage: "خطایی در ثبت شخص رخ داد. لطفاً دوباره تلاش کنید."));
            return Page();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected error while registering a person.");
            Errors.Add("خطایی در ثبت شخص رخ داد. لطفاً دوباره تلاش کنید.");
            return Page();
        }
    }

    public async Task<IActionResult> OnPostUpdateAsync(CancellationToken cancellationToken)
    {
        var nationalId = InputValidation.CleanNationalId(EditInput.NationalId);
        EditInput.NationalId = nationalId;
        EditInput.FirstName = InputValidation.CleanText(EditInput.FirstName);
        EditInput.LastName = InputValidation.CleanText(EditInput.LastName);

        if (!InputValidation.IsValidNationalId(nationalId))
        {
            Errors.Add("شناسه شخص برای ویرایش معتبر نیست.");
        }

        ValidateName(EditInput.FirstName, "نام");
        ValidateName(EditInput.LastName, "نام خانوادگی");

        var imageResult = await ValidateImageAsync(EditInput.ImageFile, cancellationToken);

        if (Errors.Count > 0)
        {
            if (InputValidation.IsValidNationalId(nationalId))
            {
                await TryReloadForEditAsync(nationalId, cancellationToken);
            }

            return Page();
        }

        try
        {
            var affectedRows = await _personRepository.UpdateAsync(
                nationalId,
                EditInput.FirstName,
                EditInput.LastName,
                imageResult.Bytes,
                replaceImage: imageResult.Bytes is not null,
                cancellationToken: cancellationToken);

            if (affectedRows == 0)
            {
                Errors.Add("شخصی با این کد ملی یافت نشد.");
                return Page();
            }

            SuccessMessage = "اطلاعات شخص با موفقیت به‌روزرسانی شد.";
            return RedirectToPage(new { nationalId });
        }
        catch (NpgsqlException exception)
        {
            _logger.LogError(exception, "Failed to update a person.");
            Errors.Add(DatabaseErrorHelper.GetFriendlyMessage(
                exception,
                fallbackMessage: "خطایی در به‌روزرسانی اطلاعات شخص رخ داد. لطفاً دوباره تلاش کنید."));
            await TryReloadForEditAsync(nationalId, cancellationToken);
            return Page();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected error while updating a person.");
            Errors.Add("خطایی در به‌روزرسانی اطلاعات شخص رخ داد. لطفاً دوباره تلاش کنید.");
            await TryReloadForEditAsync(nationalId, cancellationToken);
            return Page();
        }
    }

    private async Task LoadFoundPersonAsync(
        string nationalId,
        CancellationToken cancellationToken,
        bool populateEditForm)
    {
        FoundPerson = await _personRepository.GetByNationalIdAsync(
            nationalId,
            cancellationToken: cancellationToken);

        if (FoundPerson is null)
        {
            PersonImageDataUrl = null;
            Errors.Add("شخصی با کد ملی واردشده در سامانه ثبت نشده است.");
            return;
        }

        SearchedNationalId = FoundPerson.NationalId;
        PersonImageDataUrl = BuildImageDataUrl(FoundPerson.Image);

        if (populateEditForm)
        {
            EditInput.NationalId = FoundPerson.NationalId;
            EditInput.FirstName = FoundPerson.FirstName;
            EditInput.LastName = FoundPerson.LastName;
        }
    }

    private async Task TryReloadForEditAsync(string nationalId, CancellationToken cancellationToken)
    {
        try
        {
            await LoadFoundPersonAsync(nationalId, cancellationToken, populateEditForm: false);

            if (FoundPerson is not null)
            {
                EditInput.NationalId = FoundPerson.NationalId;
            }
        }
        catch (NpgsqlException exception)
        {
            _logger.LogError(exception, "Failed to reload the person for editing.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected error while reloading the person for editing.");
        }
    }

    private void ValidateNationalId(string? nationalId)
    {
        if (string.IsNullOrWhiteSpace(nationalId))
        {
            Errors.Add("کد ملی را وارد کنید.");
            return;
        }

        if (!InputValidation.IsValidNationalId(nationalId))
        {
            Errors.Add("کد ملی باید دقیقاً ۱۰ رقم (۰ تا ۹) باشد.");
        }
    }

    private void ValidateName(string value, string fieldLabel)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            Errors.Add($"{fieldLabel} را وارد کنید.");
            return;
        }

        if (value.Length > 50)
        {
            Errors.Add($"{fieldLabel} نمی‌تواند بیشتر از ۵۰ نویسه باشد.");
        }
    }

    private async Task<ImageUploadValidationResult> ValidateImageAsync(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await ImageUploadValidator.ValidateAsync(file, cancellationToken);

            if (!result.IsValid && result.ErrorMessage is not null)
            {
                Errors.Add(result.ErrorMessage);
            }

            return result;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to read an uploaded image.");
            Errors.Add("خواندن فایل تصویر ناموفق بود. لطفاً دوباره تلاش کنید.");
            return ImageUploadValidationResult.Empty;
        }
    }

    private static string? BuildImageDataUrl(byte[]? image)
    {
        if (image is null || image.Length == 0)
        {
            return null;
        }

        var mimeType = ImageUploadValidator.DetectMimeType(image);
        return mimeType is null
            ? null
            : $"data:{mimeType};base64,{Convert.ToBase64String(image)}";
    }
}

public sealed class PersonRegisterInput
{
    public string? NationalId { get; set; }

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public IFormFile? ImageFile { get; set; }
}

public sealed class PersonEditInput
{
    public string? NationalId { get; set; }

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public IFormFile? ImageFile { get; set; }
}
