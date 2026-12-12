using BiteRush.BLL;
using BiteRush.BLL.Seeding;
using BiteRush.DAL;
using BiteRush.DAL.Repositories;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Globalization;

// Numbers and dates use the English format everywhere (e.g. price "199.50"),
// so prices are read correctly even if Windows is set to Arabic
CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("en-US");
CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("en-US");

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Database + Repositories + UnitOfWork
builder.Services.AddDataAccess(
    builder.Configuration.GetConnectionString("DefaultConnection")!
);

// Services (Auth, ...)
builder.Services.AddBusiness();

// Login with a cookie (admin and customer)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";               // not logged in -> go to Login
        options.AccessDeniedPath = "/Account/AccessDenied"; // wrong role -> go to AccessDenied
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
    });

var app = builder.Build();

// Create the first admin account (only if no admin exists).
// Its data comes from the "AdminSeed" section in User Secrets
using (var scope = app.Services.CreateScope())
{
    var adminSettings = builder.Configuration.GetSection("AdminSeed").Get<AdminSeedSettings>();
    await AdminSeeder.SeedAsync(
        scope.ServiceProvider.GetRequiredService<IAdminRepository>(),
        scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
        adminSettings);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseRequestLocalization("en-US");   // English number format in every request
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();   // who is the user?
app.UseAuthorization();    // is he allowed to open this page?

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();