using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MindfulStudyPlannerWeb.Data;
using MindfulStudyPlannerWeb.Models;
using MindfulStudyPlannerWeb.Services;

var builder = WebApplication.CreateBuilder(args);

// MVC контролери с изгледи
builder.Services.AddControllersWithViews();

// Връзка с базата данни
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Identity - регистрация, вход, роли
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    // Изисквания за парола
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Регистрираме алгоритъма за генериране на разписание
builder.Services.AddScoped<ScheduleGeneratorService>();

// Нужно за Identity страниците (Login, Register)
builder.Services.AddRazorPages();

var app = builder.Build();

// Попълваме базата с начални данни при стартиране
using (var scope = app.Services.CreateScope())
{
    await SeedData.InitializeAsync(scope.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// Автентикацията трябва да е преди авторизацията
app.UseAuthentication();
app.UseAuthorization();

// За Identity страниците
app.MapRazorPages();

// Стандартен маршрут - Home/Index по подразбиране
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
