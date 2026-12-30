using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;
using TrafficViolation.Supabase.Infrastructure.Data;
using TrafficViolation.Supabase.Infrastructure.Images;
using TrafficViolation.Supabase.Infrastructure.Validation;
using TrafficViolation.Supabase.Models;

namespace TrafficViolation.Supabase.Pages.Violations;

public class InquiryModel : PageModel
{
    private readonly PersonRepository _personRepository;
    private readonly CarRepository _carRepository;
    private readonly ViolationRepository _violationRepository;
    private readonly ILogger<InquiryModel> _logger;

    public InquiryModel(
        PersonRepository personRepository,
        CarRepository carRepository,
        ViolationRepository violationRepository,
        ILogger<InquiryModel> logger)
    {
        _personRepository = personRepository;
        _carRepository = carRepository;
        _violationRepository = violationRepository;
        _logger = logger;
    }

    [BindProperty]
    public PersonInquiryInput PersonInput { get; set; } = new();

    [BindProperty]
    public DateRangeInquiryInput DateRangeInput { get; set; } = new();

    [BindProperty]
    public PlateInquiryInput PlateInput { get; set; } = new();

    public string ActiveTab { get; private set; } = "person";

    public List<string> Errors { get; } = new();

    public PersonInquiryResult? PersonResult { get; private set; }

    public DateRangeInquiryResult? DateRangeResult { get; private set; }

    public PlateInquiryResult? PlateResult { get; private set; }

    public void OnGet(string? tab)
    {
        ActiveTab = tab switch
        {
            "date" => "date",
            "plate" => "plate",
            _ => "person"
        };
    }

    public async Task<IActionResult> OnPostSearchByPersonAsync(CancellationToken cancellationToken)
    {
        ActiveTab = "person";
        PersonInput.NationalId = InputValidation.CleanNationalId(PersonInput.NationalId);

        if (!ValidateNationalId(PersonInput.NationalId))
        {
            return Page();
        }

        try
        {
            var person = await _personRepository.GetByNationalIdAsync(
                PersonInput.NationalId!,
                cancellationToken: cancellationToken);

            if (person is null)
            {
                Errors.Add("شخصی با کد ملی واردشده در سامانه ثبت نشده است.");
                return Page();
            }

            var summaries = await _violationRepository.GetPersonPlateSummariesAsync(
                PersonInput.NationalId!,
                cancellationToken: cancellationToken);

            PersonResult = new PersonInquiryResult(
                person,
                summaries,
                BuildImageDataUrl(person.Image));
        }
        catch (NpgsqlException exception)
        {
            _logger.LogError(exception, "Failed person inquiry by NationalId.");
            Errors.Add(DatabaseErrorHelper.GetFriendlyMessage(
                exception,
                fallbackMessage: "خطایی در انجام استعلام رخ داد. لطفاً دوباره تلاش کنید."));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected error during person inquiry by NationalId.");
            Errors.Add("خطایی در انجام استعلام رخ داد. لطفاً دوباره تلاش کنید.");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostSearchByDateRangeAsync(CancellationToken cancellationToken)
    {
        ActiveTab = "date";
        DateRangeInput.NationalId = InputValidation.CleanNationalId(DateRangeInput.NationalId);
        DateRangeInput.FromDate = InputValidation.NormalizeDigits(DateRangeInput.FromDate).Trim();
        DateRangeInput.ToDate = InputValidation.NormalizeDigits(DateRangeInput.ToDate).Trim();

        var isValid = ValidateNationalId(DateRangeInput.NationalId);

        var fromDateIsValid = InputValidation.TryParseIsoDate(DateRangeInput.FromDate, out var fromDate);
        if (!fromDateIsValid)
        {
            Errors.Add("تاریخ شروع را به‌صورت تاریخ میلادی معتبر وارد کنید.");
            isValid = false;
        }

        var toDateIsValid = InputValidation.TryParseIsoDate(DateRangeInput.ToDate, out var toDate);
        if (!toDateIsValid)
        {
            Errors.Add("تاریخ پایان را به‌صورت تاریخ میلادی معتبر وارد کنید.");
            isValid = false;
        }

        if (fromDateIsValid && toDateIsValid && toDate < fromDate)
        {
            Errors.Add("تاریخ پایان نمی‌تواند قبل از تاریخ شروع باشد.");
            isValid = false;
        }

        if (toDateIsValid && !InputValidation.IsSupportedEndDate(toDate))
        {
            Errors.Add("تاریخ پایان حداکثر می‌تواند ۳۰ دسامبر ۹۹۹۹ میلادی باشد.");
            isValid = false;
        }

        if (!isValid)
        {
            return Page();
        }

        try
        {
            var person = await _personRepository.GetByNationalIdAsync(
                DateRangeInput.NationalId!,
                cancellationToken: cancellationToken);

            if (person is null)
            {
                Errors.Add("شخصی با کد ملی واردشده در سامانه ثبت نشده است.");
                return Page();
            }

            var violations = await _violationRepository.GetByPersonAndDateRangeAsync(
                DateRangeInput.NationalId!,
                fromDate,
                toDate,
                cancellationToken: cancellationToken);

            DateRangeResult = new DateRangeInquiryResult(person, fromDate, toDate, violations);
        }
        catch (NpgsqlException exception)
        {
            _logger.LogError(exception, "Failed person date-range inquiry.");
            Errors.Add(DatabaseErrorHelper.GetFriendlyMessage(
                exception,
                fallbackMessage: "خطایی در انجام استعلام رخ داد. لطفاً دوباره تلاش کنید."));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected error during person date-range inquiry.");
            Errors.Add("خطایی در انجام استعلام رخ داد. لطفاً دوباره تلاش کنید.");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostSearchByPlateAsync(CancellationToken cancellationToken)
    {
        ActiveTab = "plate";
        PlateInput.PlateNumber = InputValidation.CleanText(PlateInput.PlateNumber);

        if (string.IsNullOrWhiteSpace(PlateInput.PlateNumber))
        {
            Errors.Add("شماره پلاک خودرو را وارد کنید.");
            return Page();
        }

        if (PlateInput.PlateNumber.Length > 20)
        {
            Errors.Add("شماره پلاک نمی‌تواند بیشتر از ۲۰ نویسه باشد.");
            return Page();
        }

        try
        {
            var car = await _carRepository.GetByPlateNumberAsync(
                PlateInput.PlateNumber,
                cancellationToken: cancellationToken);

            if (car is null)
            {
                Errors.Add("خودرویی با شماره پلاک واردشده در سامانه ثبت نشده است.");
                return Page();
            }

            var summaries = await _violationRepository.GetPersonSummariesByPlateAsync(
                PlateInput.PlateNumber,
                cancellationToken: cancellationToken);

            PlateResult = new PlateInquiryResult(car, summaries);
        }
        catch (NpgsqlException exception)
        {
            _logger.LogError(exception, "Failed vehicle inquiry by PlateNumber.");
            Errors.Add(DatabaseErrorHelper.GetFriendlyMessage(
                exception,
                fallbackMessage: "خطایی در انجام استعلام رخ داد. لطفاً دوباره تلاش کنید."));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected error during vehicle inquiry by PlateNumber.");
            Errors.Add("خطایی در انجام استعلام رخ داد. لطفاً دوباره تلاش کنید.");
        }

        return Page();
    }

    private bool ValidateNationalId(string? nationalId)
    {
        if (string.IsNullOrWhiteSpace(nationalId))
        {
            Errors.Add("کد ملی را وارد کنید.");
            return false;
        }

        if (!InputValidation.IsValidNationalId(nationalId))
        {
            Errors.Add("کد ملی باید دقیقاً ۱۰ رقم (۰ تا ۹) باشد.");
            return false;
        }

        return true;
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

public sealed class PersonInquiryInput
{
    public string? NationalId { get; set; }
}

public sealed class DateRangeInquiryInput
{
    public string? NationalId { get; set; }

    public string? FromDate { get; set; }

    public string? ToDate { get; set; }
}

public sealed class PlateInquiryInput
{
    public string? PlateNumber { get; set; }
}

public sealed class PersonInquiryResult
{
    public PersonInquiryResult(
        Person person,
        IReadOnlyList<PersonPlateFineSummary> plateSummaries,
        string? imageDataUrl)
    {
        Person = person;
        PlateSummaries = plateSummaries;
        ImageDataUrl = imageDataUrl;
    }

    public Person Person { get; }

    public IReadOnlyList<PersonPlateFineSummary> PlateSummaries { get; }

    public string? ImageDataUrl { get; }
}

public sealed class DateRangeInquiryResult
{
    public DateRangeInquiryResult(
        Person person,
        DateOnly fromDate,
        DateOnly toDate,
        IReadOnlyList<ViolationDetail> violations)
    {
        Person = person;
        FromDate = fromDate;
        ToDate = toDate;
        Violations = violations;
    }

    public Person Person { get; }

    public DateOnly FromDate { get; }

    public DateOnly ToDate { get; }

    public IReadOnlyList<ViolationDetail> Violations { get; }

    public int TotalCount => Violations.Count;

    public decimal TotalFine => Violations.Sum(item => item.FineAmount);
}

public sealed class PlateInquiryResult
{
    public PlateInquiryResult(Car car, IReadOnlyList<PersonFineSummary> personSummaries)
    {
        Car = car;
        PersonSummaries = personSummaries;
    }

    public Car Car { get; }

    public IReadOnlyList<PersonFineSummary> PersonSummaries { get; }
}
