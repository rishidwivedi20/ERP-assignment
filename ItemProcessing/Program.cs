using Microsoft.EntityFrameworkCore;
using ItemProcessing.Data;
using ItemProcessing.Services;

var builder = WebApplication.CreateBuilder(args);

// -----------------------------------------------------------------
//  Service Registration
// -----------------------------------------------------------------

// Entity Framework Core with SQL Server
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions => sqlOptions.EnableRetryOnFailure(3)
    ));

// Application services
builder.Services.AddScoped<IItemProcessingService, ItemProcessingService>();

// MVC
builder.Services.AddControllersWithViews();

var app = builder.Build();

// -----------------------------------------------------------------
//  Middleware Pipeline
// -----------------------------------------------------------------

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Items}/{action=Index}/{id?}");

// Auto-apply pending migrations in development
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        db.Database.Migrate();
    }
    catch (Microsoft.Data.SqlClient.SqlException)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogError(
            "\n\n=======================================================\n" +
            "DATABASE CONNECTION FAILED!\n" +
            "=======================================================\n" +
            "The application could not connect to '(localdb)\\MSSQLLocalDB'.\n" +
            "Please ensure SQL Server or LocalDB is installed.\n" +
            "To fix this, open 'appsettings.json' and update the\n" +
            "'DefaultConnection' string to point to your running\n" +
            "SQL Server instance.\n" +
            "=======================================================\n\n");
    }
}

app.Run();
