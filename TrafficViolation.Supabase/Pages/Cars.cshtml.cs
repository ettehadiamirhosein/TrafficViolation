using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;
using TrafficViolation.Supabase.Infrastructure.Data;
using TrafficViolation.Supabase.Infrastructure.Validation;
using TrafficViolation.Supabase.Models;

namespace TrafficViolation.Supabase.Pages;

public class CarsModel : PageModel
{
    private readonly CarRepository _carRepository;
    private readonly ILogger<CarsModel> _logger;

    public CarsModel(CarRepository carRepository, ILogger<CarsModel> logger)
    {
        _carRepository = carRepository;
        _logger = logger;
    }

    [BindProperty]
    public CarRegisterInput RegisterInput { get; set; } = new();

    [BindProperty]
    public CarEditInput EditInput { get; set; } = new();

    [TempData]
    public string? SuccessMessage { get; set; }

    public List<string> Errors { get; } = new();

    public string? SearchedPlateNumber { get; private set; }

    public Car? FoundCar { get; private set; }

    public async Task OnGetAsync(string? plateNumber, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(plateNumber))
        {
            return;
        }

        var normalizedPlateNumber = InputValidation.CleanText(plateNumber);
        SearchedPlateNumber = normalizedPlateNumber;

        if (!InputValidation.IsValidRequiredText(normalizedPlateNumber, 20))
        {
            Errors.Add("شماره پلاک را وارد کنید؛ طول آن نباید بیشتر از ۲۰ نویسه باشد.");
            return;
        }

        try
        {
            await LoadFoundCarAsync(normalizedPlateNumber, cancellationToken, populateEditForm: true);
        }
        catch (NpgsqlException exception)
        {
            _logger.LogError(exception, "Failed to search for a car.");
            Errors.Add(DatabaseErrorHelper.GetFriendlyMessage(
                exception,
                fallbackMessage: "خطایی در دریافت اطلاعات خودرو رخ داد. لطفاً دوباره تلاش کنید."));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected error while searching for a car.");
            Errors.Add("خطایی در دریافت اطلاعات خودرو رخ داد. لطفاً دوباره تلاش کنید.");
        }
    }

    public async Task<IActionResult> OnPostRegisterAsync(CancellationToken cancellationToken)
    {
        RegisterInput.PlateNumber = InputValidation.CleanText(RegisterInput.PlateNumber);
        RegisterInput.VehicleType = InputValidation.CleanText(RegisterInput.VehicleType);
        RegisterInput.ManufactureYear = InputValidation.NormalizeDigits(RegisterInput.ManufactureYear).Trim();

        ValidatePlateNumber(RegisterInput.PlateNumber);
        ValidateVehicleType(RegisterInput.VehicleType);
        var yearIsValid = ValidateManufactureYear(RegisterInput.ManufactureYear, out var manufactureYear);

        if (Errors.Count > 0 || !yearIsValid)
        {
            return Page();
        }

        try
        {
            await _carRepository.AddAsync(
                new Car
                {
                    PlateNumber = RegisterInput.PlateNumber,
                    VehicleType = RegisterInput.VehicleType,
                    ManufactureYear = manufactureYear
                },
                cancellationToken: cancellationToken);

            SuccessMessage = "خودروی جدید با موفقیت ثبت شد.";
            return RedirectToPage(new { plateNumber = RegisterInput.PlateNumber });
        }
        catch (NpgsqlException exception)
        {
            _logger.LogError(exception, "Failed to register a car.");
            Errors.Add(DatabaseErrorHelper.GetFriendlyMessage(
                exception,
                duplicateMessage: "خودرویی با این شماره پلاک از قبل در سامانه ثبت شده است.",
                fallbackMessage: "خطایی در ثبت خودرو رخ داد. لطفاً دوباره تلاش کنید."));
            return Page();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected error while registering a car.");
            Errors.Add("خطایی در ثبت خودرو رخ داد. لطفاً دوباره تلاش کنید.");
            return Page();
        }
    }

    public async Task<IActionResult> OnPostUpdateAsync(CancellationToken cancellationToken)
    {
        var plateNumber = InputValidation.CleanText(EditInput.PlateNumber);
        EditInput.PlateNumber = plateNumber;
        EditInput.VehicleType = InputValidation.CleanText(EditInput.VehicleType);
        EditInput.ManufactureYear = InputValidation.NormalizeDigits(EditInput.ManufactureYear).Trim();

        if (!InputValidation.IsValidRequiredText(plateNumber, 20))
        {
            Errors.Add("شناسه خودرو برای ویرایش معتبر نیست.");
        }

        ValidateVehicleType(EditInput.VehicleType);
        var yearIsValid = ValidateManufactureYear(EditInput.ManufactureYear, out var manufactureYear);

        if (Errors.Count > 0 || !yearIsValid)
        {
            if (InputValidation.IsValidRequiredText(plateNumber, 20))
            {
                await TryReloadForEditAsync(plateNumber, cancellationToken);
            }

            return Page();
        }

        try
        {
            var affectedRows = await _carRepository.UpdateAsync(
                plateNumber,
                EditInput.VehicleType,
                manufactureYear,
                cancellationToken: cancellationToken);

            if (affectedRows == 0)
            {
                Errors.Add("خودرویی با این شماره پلاک یافت نشد.");
                return Page();
            }

            SuccessMessage = "اطلاعات خودرو با موفقیت به‌روزرسانی شد.";
            return RedirectToPage(new { plateNumber });
        }
        catch (NpgsqlException exception)
        {
            _logger.LogError(exception, "Failed to update a car.");
            Errors.Add(DatabaseErrorHelper.GetFriendlyMessage(
                exception,
                fallbackMessage: "خطایی در به‌روزرسانی اطلاعات خودرو رخ داد. لطفاً دوباره تلاش کنید."));
            await TryReloadForEditAsync(plateNumber, cancellationToken);
            return Page();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected error while updating a car.");
            Errors.Add("خطایی در به‌روزرسانی اطلاعات خودرو رخ داد. لطفاً دوباره تلاش کنید.");
            await TryReloadForEditAsync(plateNumber, cancellationToken);
            return Page();
        }
    }

    private async Task LoadFoundCarAsync(
        string plateNumber,
        CancellationToken cancellationToken,
        bool populateEditForm)
    {
        FoundCar = await _carRepository.GetByPlateNumberAsync(
            plateNumber,
            cancellationToken: cancellationToken);

        if (FoundCar is null)
        {
            Errors.Add("خودرویی با شماره پلاک واردشده در سامانه ثبت نشده است.");
            return;
        }

        SearchedPlateNumber = FoundCar.PlateNumber;

        if (populateEditForm)
        {
            EditInput.PlateNumber = FoundCar.PlateNumber;
            EditInput.VehicleType = FoundCar.VehicleType;
            EditInput.ManufactureYear = FoundCar.ManufactureYear.ToString(
                System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    private async Task TryReloadForEditAsync(string plateNumber, CancellationToken cancellationToken)
    {
        try
        {
            await LoadFoundCarAsync(plateNumber, cancellationToken, populateEditForm: false);

            if (FoundCar is not null)
            {
                EditInput.PlateNumber = FoundCar.PlateNumber;
            }
        }
        catch (NpgsqlException exception)
        {
            _logger.LogError(exception, "Failed to reload the car for editing.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected error while reloading the car for editing.");
        }
    }

    private void ValidatePlateNumber(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            Errors.Add("شماره پلاک را وارد کنید.");
            return;
        }

        if (value.Length > 20)
        {
            Errors.Add("شماره پلاک نمی‌تواند بیشتر از ۲۰ نویسه باشد.");
        }
    }

    private void ValidateVehicleType(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            Errors.Add("نوع خودرو را وارد کنید.");
            return;
        }

        if (value.Length > 50)
        {
            Errors.Add("نوع خودرو نمی‌تواند بیشتر از ۵۰ نویسه باشد.");
        }
    }

    private bool ValidateManufactureYear(string? value, out short manufactureYear)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            Errors.Add("سال ساخت را وارد کنید.");
            manufactureYear = 0;
            return false;
        }

        if (!InputValidation.TryParseManufactureYear(value, out manufactureYear))
        {
            Errors.Add("سال ساخت باید یک عدد صحیح در محدوده نوع SMALLINT (از ۳۲۷۶۸- تا ۳۲۷۶۷) باشد.");
            return false;
        }

        return true;
    }
}

public sealed class CarRegisterInput
{
    public string? PlateNumber { get; set; }

    public string VehicleType { get; set; } = string.Empty;

    public string? ManufactureYear { get; set; }
}

public sealed class CarEditInput
{
    public string? PlateNumber { get; set; }

    public string VehicleType { get; set; } = string.Empty;

    public string? ManufactureYear { get; set; }
}
