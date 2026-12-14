using BiteRush.BLL;
using BiteRush.BLL.Seeding;
using BiteRush.BLL.Services;
using BiteRush.DAL;
using BiteRush.DAL.Repositories;
using Food_Delivery_System___BITERUSH.Helpers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;

// Numbers and dates use the English format everywhere (e.g. price "199.50"),
// so prices are read correctly even if Windows is set to Arabic
CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("en-US");
CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("en-US");

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddHttpContextAccessor();
builder.Services.AddControllersWithViews(options =>
{
    // Errors added with ModelState.AddModelError(...) are shown in Arabic when the site is Arabic
    options.Filters.Add<TranslateMessagesFilter>();

    // The built-in messages (e.g. a letter typed in the price box) -> our simple messages (Messages.cs)
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(_ => Messages.ForCurrentRequest("This field is required."));
    messages.SetMissingBindRequiredValueAccessor(_ => Messages.ForCurrentRequest("This field is required."));
    messages.SetAttemptedValueIsInvalidAccessor((_, _) => Messages.ForCurrentRequest("Please enter a valid value."));
    messages.SetUnknownValueIsInvalidAccessor(_ => Messages.ForCurrentRequest("Please enter a valid value."));
    messages.SetValueIsInvalidAccessor(_ => Messages.ForCurrentRequest("Please enter a valid value."));
    messages.SetValueMustBeANumberAccessor(_ => Messages.ForCurrentRequest("Please enter a number."));
})
// [Required], [StringLength], ... messages in English or Arabic (MessagesLocalizer in Messages.cs)
.AddDataAnnotationsLocalization(options =>
    options.DataAnnotationLocalizerProvider = (type, factory) => new MessagesLocalizer());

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

        // On every request: is the account still there? (a deleted customer is logged out at once,
        // even if he still has an old login cookie or the admin deleted him)
        options.Events.OnValidatePrincipal = async context =>
        {
            string? id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            string? role = context.Principal?.FindFirstValue(ClaimTypes.Role);

            var authService = context.HttpContext.RequestServices.GetRequiredService<IAuthService>();

            if (!int.TryParse(id, out int userId) || role == null || !await authService.IsAccountActiveAsync(userId, role))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

// Login rate limit: 5 tries per minute for each IP address
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("login", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    // Too many tries -> back to the Login page with a message
    options.OnRejected = (context, cancellationToken) =>
    {
        context.HttpContext.Response.Redirect("/Account/Login?tooMany=true");
        return ValueTask.CompletedTask;
    };
});

// Saves / checks / deletes product pictures in wwwroot/images/products
builder.Services.AddScoped<ProductImageStore>();

var app = builder.Build();

// Messages.cs needs the current request to know the language
Messages.Init(app.Services.GetRequiredService<IHttpContextAccessor>());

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
app.UseRateLimiter();      // login tries limit

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();