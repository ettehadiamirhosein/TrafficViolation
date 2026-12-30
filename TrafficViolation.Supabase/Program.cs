using TrafficViolation.Supabase.Configuration;
using TrafficViolation.Supabase.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<DatabaseOptions>(
    builder.Configuration.GetSection(DatabaseOptions.SectionName));
builder.Services.AddScoped<DatabaseConnectionService>();
builder.Services.AddScoped<PersonRepository>();
builder.Services.AddScoped<CarRepository>();
builder.Services.AddScoped<ViolationRepository>();
builder.Services.AddRazorPages();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
    .WithStaticAssets();

app.Run();
