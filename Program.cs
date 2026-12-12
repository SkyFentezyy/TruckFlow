using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using TruckFlow.Data;
using TruckFlow.Models;
using TruckFlow.Services;
using Microsoft.AspNetCore.Http.Features;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(connectionString));

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequiredLength = 6;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;
        options.Lockout.MaxFailedAccessAttempts = 8;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(10);
    options.SlidingExpiration = true;
    options.Cookie.Name = "TruckFlow.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 20 * 1024 * 1024;
});

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AuthorizeFilter());
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    options.ModelBindingMessageProvider.SetValueIsInvalidAccessor(v => $"Некоректне значення «{v}».");
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(v => $"Вкажіть значення для поля «{v}».");
    options.ModelBindingMessageProvider.SetMissingBindRequiredValueAccessor(name => $"Вкажіть значення для поля «{name}».");
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((v, name) => $"Некоректне значення «{v}» для поля «{name}».");
    options.ModelBindingMessageProvider.SetNonPropertyAttemptedValueIsInvalidAccessor(v => $"Некоректне значення «{v}».");
    options.ModelBindingMessageProvider.SetUnknownValueIsInvalidAccessor(name => $"Некоректне значення для поля «{name}».");
    options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(name => $"Поле «{name}» має бути числом.");
    options.ModelBindingMessageProvider.SetMissingKeyOrValueAccessor(() => "Вкажіть значення.");
    options.ModelBindingMessageProvider.SetMissingRequestBodyRequiredValueAccessor(() => "Порожній запит.");
    options.ModelMetadataDetailsProviders.Add(new UkrainianValidationMetadataProvider());
    options.ModelMetadataDetailsProviders.Add(new EmptyStringMetadataProvider());
});
builder.Services.AddResponseCompression();

var app = builder.Build();

if (app.Environment.IsDevelopment())
    app.UseDeveloperExceptionPage();
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/StatusCode", "?code={0}");
app.UseResponseCompression();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok", time = DateTime.UtcNow }));
app.MapControllerRoute(name: "default", pattern: "{controller=Dashboard}/{action=Index}/{id?}");

await DatabaseInitializer.InitializeAsync(app);

app.Run();
