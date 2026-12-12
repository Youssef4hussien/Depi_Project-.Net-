using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ParkSmart_MVC.BackgroundServices;
using ParkSmart_MVC.Data;
using ParkSmart_MVC.Hubs;
using ParkSmart_MVC.Models;
using ParkSmart_MVC.Services;

// Use one culture everywhere so numbers like 20.5 always parse and print the same way
var appCulture = new System.Globalization.CultureInfo("en-US");
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = appCulture;
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = appCulture;

var builder = WebApplication.CreateBuilder(args);

// Database (SQL Server)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity with roles (Admin / Attendant / Customer)
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 6;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
});

builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();

// Business services
builder.Services.Configure<ReservationOptions>(builder.Configuration.GetSection(ReservationOptions.Section));
builder.Services.AddScoped<ISlotService, SlotService>();
builder.Services.AddScoped<IPricingService, PricingService>();
builder.Services.AddScoped<IReservationService, ReservationService>();
builder.Services.AddScoped<ISessionService, SessionService>();
builder.Services.AddScoped<IVehicleService, VehicleService>();
builder.Services.AddScoped<IGarageQueryService, GarageQueryService>();
builder.Services.AddScoped<IInvoiceService, InvoiceService>();
builder.Services.AddScoped<IGarageAdminService, GarageAdminService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddHostedService<ReservationExpiryService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.MapHub<ParkingHub>("/parkingHub");

await SeedData.InitializeAsync(app.Services);

app.Run();
