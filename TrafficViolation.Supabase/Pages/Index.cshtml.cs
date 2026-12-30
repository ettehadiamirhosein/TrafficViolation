using Microsoft.AspNetCore.Mvc.RazorPages;
using TrafficViolation.Supabase.Infrastructure.Data;

namespace TrafficViolation.Supabase.Pages;

public class IndexModel : PageModel
{
    private readonly DatabaseConnectionService _databaseConnectionService;

    public IndexModel(DatabaseConnectionService databaseConnectionService)
    {
        _databaseConnectionService = databaseConnectionService;
    }

    public DatabaseConnectionResult ConnectionTest { get; private set; } =
        new(false, null, null, "وضعیت اتصال بررسی نشده است.");

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        ConnectionTest = await _databaseConnectionService.TestConnectionAsync(cancellationToken);
    }
}
