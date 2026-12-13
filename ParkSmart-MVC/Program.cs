using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ParkSmart_MVC.Data;
using ParkSmart_MVC.Models;
using ParkSmart_MVC.Services;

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

// Services (uncomment each one when its owner pushes it)
builder.Services.AddScoped<IGarageService, GarageService>();       // Ammar
builder.Services.AddScoped<IGarageLayoutService, GarageLayoutService>();   // Ammar
builder.Services.AddScoped<IGarageMapService, GarageMapService>();         // Ammar
builder.Services.AddScoped<IPricingRuleService, PricingRuleService>();     // Ammar

// builder.Services.AddScoped<ISlotService, SlotService>();               // Mohamed Khaled
// builder.Services.AddScoped<IReservationService, ReservationService>(); // Kamel
// builder.Services.AddScoped<IPricingService, PricingService>();         // Mostafa Amin
// builder.Services.AddHostedService<ReservationExpiryService>();         // Kamel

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

// app.MapHub<ParkingHub>("/parkingHub");   // Mohamed Khaled

await SeedData.InitializeAsync(app.Services);

app.Run();
