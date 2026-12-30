using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;
using TrafficViolation.Supabase.Infrastructure.Data;
using TrafficViolation.Supabase.Infrastructure.Validation;
using TrafficViolation.Supabase.Models;

namespace TrafficViolation.Supabase.Pages.Violations;

public class RegisterModel : PageModel
{
    private readonly ViolationRepository _violationRepository;
    private readonly PersonRepository _personRepository;
    private readonly CarRepository _carRepository;
    private readonly ILogger<RegisterModel> _logger;

    public RegisterModel(
        ViolationRepository violationRepository,
        PersonRepository personRepository,
        CarRepository carRepository,
        ILogger<RegisterModel> logger)
    {
        _violationRepository = violationRepository;
        _personRepository = personRepository;
        _carRepository = carRepository;
        _logger = logger;
    }

    [BindProperty]
    public ViolationRegisterInput RegisterInput { get; set; } = new();

    [BindProperty]
    public ViolationLookupInput LookupInput { get; set; } = new();

    [BindProperty]
    public ViolationEditInput EditInput { get; set; } = new();

    [TempData]
    public string? SuccessMessage { get; set; }

    public List<string> Errors { get; } = new();

    public IReadOnlyList<Person> People { get; private set; } = Array.Empty<Person>();

    public IReadOnlyList<Car> Cars { get; private set; } = Array.Empty<Car>();

    public Violation? FoundViolation { get; private set; }

    public async Task OnGetAsync(
        string? personNationalId,
        string? plateNumber,
        string? violationDateTime,
        CancellationToken cancellationToken)
    {
        await LoadLookupsAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(personNationalId) &&
            string.IsNullOrWhiteSpace(plateNumber) &&
            string.IsNullOrWhiteSpace(violationDateTime))
        {
            return;
        }

        var nationalId = InputValidation.CleanNationalId(personNationalId);
        var plate = InputValidation.CleanText(plateNumber);
        var dateTimeText = InputValidation.CleanText(violationDateTime);

        LookupInput.PersonNationalId = nationalId;
        LookupInput.PlateNumber = plate;
        LookupInput.ViolationDateTime = dateTimeText;

        if (!ValidateKeyFields(nationalId, plate, dateTimeText, out var dateTime))
        {
            return;
        }

        try
        {
            await TryLoadViolationAsync(
                nationalId, plate, dateTime, populateEditForm: true, cancellationToken);
        }
        catch (NpgsqlException exception)
        {
            _logger.LogError(exception, "Failed to retrieve a violation by its composite key.");
            Errors.Add(DatabaseErrorHelper.GetFriendlyMessage(
                exception,
                fallbackMessage: "خطایی در بازیابی اطلاعات تخلف رخ داد. لطفاً دوباره تلاش کنید."));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected error while retrieving a violation.");
            Errors.Add("خطایی در بازیابی اطلاعات تخلف رخ داد. لطفاً دوباره تلاش کنید.");
        }
    }

    public async Task<IActionResult> OnPostRegisterAsync(CancellationToken cancellationToken)
    {
        RegisterInput.PersonNationalId = InputValidation.CleanNationalId(RegisterInput.PersonNationalId);
        RegisterInput.PlateNumber = InputValidation.CleanText(RegisterInput.PlateNumber);
        RegisterInput.ViolationDateTime = InputValidation.CleanText(RegisterInput.ViolationDateTime);
        RegisterInput.ViolationType = InputValidation.CleanText(RegisterInput.ViolationType);
        RegisterInput.FineAmount = InputValidation.NormalizeDigits(RegisterInput.FineAmount)
            .Trim()
            .Replace('٫', '.');

        var nationalIdIsValid = ValidateNationalId(RegisterInput.PersonNationalId);
        var plateNumberIsValid = ValidatePlateNumber(RegisterInput.PlateNumber);
        var dateTimeIsValid = ValidateDateTime(RegisterInput.ViolationDateTime, out var violationDateTime);
        ValidateViolationType(RegisterInput.ViolationType);
        var fineAmountIsValid = ValidateFineAmount(RegisterInput.FineAmount, out var fineAmount);

        if (nationalIdIsValid &&
            plateNumberIsValid &&
            dateTimeIsValid &&
            fineAmountIsValid &&
            Errors.Count == 0)
        {
            try
            {
                if (!await _personRepository.ExistsAsync(
                        RegisterInput.PersonNationalId!,
                        cancellationToken: cancellationToken))
                {
                    Errors.Add("شخصی با کد ملی واردشده در سامانه ثبت نشده است. ابتدا شخص را در بخش مدیریت افراد ثبت کنید.");
                }

                if (!await _carRepository.ExistsAsync(
                        RegisterInput.PlateNumber!,
                        cancellationToken: cancellationToken))
                {
                    Errors.Add("خودرویی با شماره پلاک واردشده در سامانه ثبت نشده است. ابتدا خودرو را در بخش مدیریت خودروها ثبت کنید.");
                }
            }
            catch (NpgsqlException exception)
            {
                _logger.LogError(exception, "Failed to validate violation foreign keys.");
                Errors.Add(DatabaseErrorHelper.GetFriendlyMessage(
                    exception,
                    fallbackMessage: "خطایی در بررسی اطلاعات شخص و خودرو رخ داد. لطفاً دوباره تلاش کنید."));
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Unexpected error while validating violation foreign keys.");
                Errors.Add("خطایی در بررسی اطلاعات شخص و خودرو رخ داد. لطفاً دوباره تلاش کنید.");
            }
        }

        if (Errors.Count > 0)
        {
            await LoadLookupsAsync(cancellationToken);
            return Page();
        }

        try
        {
            await _violationRepository.AddAsync(
                new Violation
                {
                    PersonNationalId = RegisterInput.PersonNationalId!,
                    PlateNumber = RegisterInput.PlateNumber!,
                    ViolationDateTime = violationDateTime,
                    ViolationType = RegisterInput.ViolationType,
                    FineAmount = fineAmount
                },
                cancellationToken: cancellationToken);

            SuccessMessage = "تخلف جدید با موفقیت ثبت شد.";
            return RedirectToPage(new
            {
                personNationalId = RegisterInput.PersonNationalId,
                plateNumber = RegisterInput.PlateNumber,
                violationDateTime = InputValidation.FormatDateTimeLocal(violationDateTime)
            });
        }
        catch (NpgsqlException exception)
        {
            _logger.LogError(exception, "Failed to register a violation.");
            Errors.Add(DatabaseErrorHelper.GetFriendlyMessage(
                exception,
                duplicateMessage: "تخلفی با همین شخص، خودرو و تاریخ/ساعت از قبل ثبت شده است.",
                fallbackMessage: "خطایی در ثبت تخلف رخ داد. لطفاً دوباره تلاش کنید."));
            await LoadLookupsAsync(cancellationToken);
            return Page();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected error while registering a violation.");
            Errors.Add("خطایی در ثبت تخلف رخ داد. لطفاً دوباره تلاش کنید.");
            await LoadLookupsAsync(cancellationToken);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostFindAsync(CancellationToken cancellationToken)
    {
        LookupInput.PersonNationalId = InputValidation.CleanNationalId(LookupInput.PersonNationalId);
        LookupInput.PlateNumber = InputValidation.CleanText(LookupInput.PlateNumber);
        LookupInput.ViolationDateTime = InputValidation.CleanText(LookupInput.ViolationDateTime);

        if (ValidateKeyFields(
                LookupInput.PersonNationalId,
                LookupInput.PlateNumber,
                LookupInput.ViolationDateTime,
                out var violationDateTime))
        {
            try
            {
                await TryLoadViolationAsync(
                    LookupInput.PersonNationalId!,
                    LookupInput.PlateNumber,
                    violationDateTime,
                    populateEditForm: true,
                    cancellationToken);

                if (FoundViolation is not null)
                {
                    LookupInput.ViolationDateTime =
                        InputValidation.FormatDateTimeLocal(FoundViolation.ViolationDateTime);
                }
            }
            catch (NpgsqlException exception)
            {
                _logger.LogError(exception, "Failed to retrieve a violation for editing.");
                Errors.Add(DatabaseErrorHelper.GetFriendlyMessage(
                    exception,
                    fallbackMessage: "خطایی در بازیابی اطلاعات تخلف رخ داد. لطفاً دوباره تلاش کنید."));
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Unexpected error while retrieving a violation for editing.");
                Errors.Add("خطایی در بازیابی اطلاعات تخلف رخ داد. لطفاً دوباره تلاش کنید.");
            }
        }

        await LoadLookupsAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostUpdateAsync(CancellationToken cancellationToken)
    {
        EditInput.PersonNationalId = InputValidation.CleanNationalId(EditInput.PersonNationalId);
        EditInput.PlateNumber = InputValidation.CleanText(EditInput.PlateNumber);
        EditInput.ViolationDateTime = InputValidation.CleanText(EditInput.ViolationDateTime);
        EditInput.ViolationType = InputValidation.CleanText(EditInput.ViolationType);
        EditInput.FineAmount = InputValidation.NormalizeDigits(EditInput.FineAmount)
            .Trim()
            .Replace('٫', '.');

        var keyIsValid = ValidateKeyFields(
            EditInput.PersonNationalId,
            EditInput.PlateNumber,
            EditInput.ViolationDateTime,
            out var violationDateTime);
        ValidateViolationType(EditInput.ViolationType);
        var fineAmountIsValid = ValidateFineAmount(EditInput.FineAmount, out var fineAmount);

        if (!keyIsValid || !fineAmountIsValid || Errors.Count > 0)
        {
            if (keyIsValid)
            {
                await TryReloadViolationForEditAsync(
                    EditInput.PersonNationalId!, EditInput.PlateNumber, violationDateTime, cancellationToken);
            }

            await LoadLookupsAsync(cancellationToken);
            return Page();
        }

        try
        {
            var affectedRows = await _violationRepository.UpdateAsync(
                EditInput.PersonNationalId!,
                EditInput.PlateNumber,
                violationDateTime,
                EditInput.ViolationType,
                fineAmount,
                cancellationToken: cancellationToken);

            if (affectedRows == 0)
            {
                Errors.Add("تخلفی با مشخصات واردشده یافت نشد و اطلاعاتی به‌روزرسانی نشد.");
                await LoadLookupsAsync(cancellationToken);
                return Page();
            }

            SuccessMessage = "اطلاعات تخلف با موفقیت به‌روزرسانی شد.";
            return RedirectToPage(new
            {
                personNationalId = EditInput.PersonNationalId,
                plateNumber = EditInput.PlateNumber,
                violationDateTime = InputValidation.FormatDateTimeLocal(violationDateTime)
            });
        }
        catch (NpgsqlException exception)
        {
            _logger.LogError(exception, "Failed to update a violation.");
            Errors.Add(DatabaseErrorHelper.GetFriendlyMessage(
                exception,
                fallbackMessage: "خطایی در به‌روزرسانی اطلاعات تخلف رخ داد. لطفاً دوباره تلاش کنید."));
            await TryReloadViolationForEditAsync(
                EditInput.PersonNationalId!, EditInput.PlateNumber, violationDateTime, cancellationToken);
            await LoadLookupsAsync(cancellationToken);
            return Page();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected error while updating a violation.");
            Errors.Add("خطایی در به‌روزرسانی اطلاعات تخلف رخ داد. لطفاً دوباره تلاش کنید.");
            await TryReloadViolationForEditAsync(
                EditInput.PersonNationalId!, EditInput.PlateNumber, violationDateTime, cancellationToken);
            await LoadLookupsAsync(cancellationToken);
            return Page();
        }
    }

    private async Task LoadLookupsAsync(CancellationToken cancellationToken)
    {
        try
        {
            People = await _personRepository.GetAllAsync(cancellationToken: cancellationToken);
            Cars = await _carRepository.GetAllAsync(cancellationToken: cancellationToken);
        }
        catch (NpgsqlException exception)
        {
            _logger.LogError(exception, "Failed to load people and cars for the violation form.");
            Errors.Add(DatabaseErrorHelper.GetFriendlyMessage(
                exception,
                fallbackMessage: "خطایی در دریافت فهرست اشخاص و خودروها رخ داد. لطفاً دوباره تلاش کنید."));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected error while loading people and cars for the violation form.");
            Errors.Add("خطایی در دریافت فهرست اشخاص و خودروها رخ داد. لطفاً دوباره تلاش کنید.");
        }
    }

    private async Task TryLoadViolationAsync(
        string nationalId,
        string plateNumber,
        DateTime violationDateTime,
        bool populateEditForm,
        CancellationToken cancellationToken)
    {
        FoundViolation = await _violationRepository.GetByKeyAsync(
            nationalId,
            plateNumber,
            violationDateTime,
            cancellationToken: cancellationToken);

        if (FoundViolation is null)
        {
            Errors.Add("تخلفی با مشخصات واردشده یافت نشد.");
            return;
        }

        if (populateEditForm)
        {
            EditInput.PersonNationalId = FoundViolation.PersonNationalId;
            EditInput.PlateNumber = FoundViolation.PlateNumber;
            EditInput.ViolationDateTime = InputValidation.FormatDateTimeLocal(FoundViolation.ViolationDateTime);
            EditInput.ViolationType = FoundViolation.ViolationType;
            EditInput.FineAmount = InputValidation.FormatFineAmountInput(FoundViolation.FineAmount);
        }
    }

    private async Task TryReloadViolationForEditAsync(
        string nationalId,
        string plateNumber,
        DateTime violationDateTime,
        CancellationToken cancellationToken)
    {
        try
        {
            FoundViolation = await _violationRepository.GetByKeyAsync(
                nationalId,
                plateNumber,
                violationDateTime,
                cancellationToken: cancellationToken);

            if (FoundViolation is not null)
            {
                EditInput.PersonNationalId = FoundViolation.PersonNationalId;
                EditInput.PlateNumber = FoundViolation.PlateNumber;
                EditInput.ViolationDateTime =
                    InputValidation.FormatDateTimeLocal(FoundViolation.ViolationDateTime);
            }
        }
        catch (NpgsqlException exception)
        {
            _logger.LogError(exception, "Failed to reload the violation for editing.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected error while reloading the violation for editing.");
        }
    }

    private bool ValidateKeyFields(
        string? nationalId,
        string? plateNumber,
        string? dateTimeText,
        out DateTime violationDateTime)
    {
        var isValid = true;
        violationDateTime = default;

        if (!ValidateNationalId(nationalId))
        {
            isValid = false;
        }

        if (!ValidatePlateNumber(plateNumber))
        {
            isValid = false;
        }

        if (!ValidateDateTime(dateTimeText, out violationDateTime))
        {
            isValid = false;
        }

        return isValid;
    }

    private bool ValidateNationalId(string? nationalId)
    {
        if (string.IsNullOrWhiteSpace(nationalId))
        {
            Errors.Add("کد ملی شخص را وارد کنید.");
            return false;
        }

        if (!InputValidation.IsValidNationalId(nationalId))
        {
            Errors.Add("کد ملی باید دقیقاً ۱۰ رقم (۰ تا ۹) باشد.");
            return false;
        }

        return true;
    }

    private bool ValidatePlateNumber(string? plateNumber)
    {
        if (string.IsNullOrWhiteSpace(plateNumber))
        {
            Errors.Add("شماره پلاک خودرو را وارد کنید.");
            return false;
        }

        if (plateNumber.Length > 20)
        {
            Errors.Add("شماره پلاک نمی‌تواند بیشتر از ۲۰ نویسه باشد.");
            return false;
        }

        return true;
    }

    private bool ValidateDateTime(string? dateTimeText, out DateTime violationDateTime)
    {
        if (string.IsNullOrWhiteSpace(dateTimeText))
        {
            Errors.Add("تاریخ و ساعت تخلف را وارد کنید.");
            violationDateTime = default;
            return false;
        }

        if (!InputValidation.TryParseDateTimeLocal(dateTimeText, out violationDateTime))
        {
            Errors.Add("تاریخ و ساعت تخلف معتبر نیست. لطفاً از فرمت تاریخ و ساعت میلادی استفاده کنید.");
            return false;
        }

        return true;
    }

    private void ValidateViolationType(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            Errors.Add("نوع تخلف را وارد کنید.");
            return;
        }

        if (value.Length > 100)
        {
            Errors.Add("نوع تخلف نمی‌تواند بیشتر از ۱۰۰ نویسه باشد.");
        }
    }

    private bool ValidateFineAmount(string? fineAmountText, out decimal fineAmount)
    {
        if (string.IsNullOrWhiteSpace(fineAmountText))
        {
            Errors.Add("مبلغ جریمه را وارد کنید.");
            fineAmount = 0;
            return false;
        }

        if (!InputValidation.TryParseFineAmount(fineAmountText, out fineAmount))
        {
            Errors.Add("مبلغ جریمه باید عددی غیرمنفی با حداکثر ۱۰ رقم صحیح و ۲ رقم اعشار باشد.");
            return false;
        }

        return true;
    }
}

public sealed class ViolationRegisterInput
{
    public string? PersonNationalId { get; set; }

    public string? PlateNumber { get; set; }

    public string? ViolationDateTime { get; set; }

    public string ViolationType { get; set; } = string.Empty;

    public string? FineAmount { get; set; }
}

public sealed class ViolationLookupInput
{
    public string? PersonNationalId { get; set; }

    public string? PlateNumber { get; set; }

    public string? ViolationDateTime { get; set; }
}

public sealed class ViolationEditInput
{
    public string? PersonNationalId { get; set; }

    public string? PlateNumber { get; set; }

    public string? ViolationDateTime { get; set; }

    public string ViolationType { get; set; } = string.Empty;

    public string? FineAmount { get; set; }
}
