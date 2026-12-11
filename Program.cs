using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;
using SmartLibrary.Services;
using Microsoft.AspNetCore.Identity;
using SmartLibrary.Models;
using QuestPDF.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
Console.WriteLine("Razorpay Key ID: " +
    builder.Configuration["Razorpay:KeyId"]);

Console.WriteLine("Razorpay Secret Exists: " +
    !string.IsNullOrWhiteSpace(builder.Configuration["Razorpay:KeySecret"]));

builder.Services.AddControllersWithViews();
builder.Services.AddScoped<PasswordHasher<LibraryUser>>();

builder.Services.AddScoped<PasswordHasher<DeliveryPerson>>();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(20);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});

builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<SmartLibrary.Filters.AdminAuthorizeFilter>();

builder.Services.AddScoped<SmartLibrary.Filters.DeliveryAuthorizeFilter>();

builder.Services.AddDbContext<LibraryDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    ));

// Email service for OTP verification
builder.Services.AddScoped<IEmailService, EmailService>();
// Book inventory service
builder.Services.AddScoped<SmartLibrary.Services.BookInventoryService>();
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthorization();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    try
    {
        var db = services.GetRequiredService<LibraryDbContext>();

        db.Database.Migrate();

        SmartLibrary.Data.SeedData.Initialize(db);

        await SmartLibrary.Data.DeliveryAreaSeeder.SeedAsync(db);
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Database initialization failed. The application started without completing database initialization.");
    }
}

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();