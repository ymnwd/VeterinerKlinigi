using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Mcp;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Kullanıcı girişi (Identity) ayarları.
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    {
        // E-posta onayı beklemeden giriş yapılabilsin.
        options.SignIn.RequireConfirmedAccount = false;

        // Basit şifre kuralı: en az 3 karakter yeterli (admin şifresi "sau").
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddRoles<IdentityRole>() // Rol desteği (Admin, Veteriner, Uye)
    .AddEntityFrameworkStores<ApplicationDbContext>();

// REST API iki yolla kullanılabilir: tarayıcıdaki giriş çerezi veya /api/giris adresinden alınan token.
builder.Services.AddAuthentication().AddBearerToken(IdentityConstants.BearerScheme);
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Roller.ApiPolitikasi, politika => politika
        .AddAuthenticationSchemes(IdentityConstants.ApplicationScheme, IdentityConstants.BearerScheme)
        .RequireAuthenticatedUser());

// Servis katmanı: iş kuralları burada. MVC, REST API ve MCP aynı servisleri kullanır.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAktifKullanici, AktifKullanici>();
builder.Services.AddScoped<IFotografService, FotografService>();
builder.Services.AddScoped<IEvcilHayvanService, EvcilHayvanService>();
builder.Services.AddScoped<IAsiKaydiService, AsiKaydiService>();
builder.Services.AddScoped<ICalismaSaatiService, CalismaSaatiService>();
builder.Services.AddScoped<IRandevuService, RandevuService>();
builder.Services.AddScoped<IVeterinerService, VeterinerService>();
builder.Services.AddScoped<IRaporService, RaporService>();

builder.Services.AddControllersWithViews(options =>
{
    // Boş veya hatalı değerlerde hazır İngilizce mesajlar yerine Türkçe mesaj göster.
    var mesajlar = options.ModelBindingMessageProvider;
    mesajlar.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
    mesajlar.SetAttemptedValueIsInvalidAccessor((deger, alan) => "Girilen değer geçersiz.");
    mesajlar.SetValueMustBeANumberAccessor(alan => "Lütfen bir sayı girin.");
});

// Identity'nin hazır sayfalarından kullanmadıklarımızı kapat (adres yazılsa da 404 döner).
string[] kapaliSayfalar =
[
    "ForgotPassword", "ForgotPasswordConfirmation", "ResetPassword", "ResetPasswordConfirmation",
    "ResendEmailConfirmation", "ExternalLogin", "LoginWith2fa", "LoginWithRecoveryCode", "ConfirmEmailChange",
    // Hesap ayarları tek sayfada: Manage/Index (Hesabım).
    "Manage/Email", "Manage/ChangePassword", "Manage/SetPassword", "Manage/ExternalLogins",
    "Manage/TwoFactorAuthentication", "Manage/EnableAuthenticator", "Manage/ResetAuthenticator",
    "Manage/GenerateRecoveryCodes", "Manage/ShowRecoveryCodes", "Manage/Disable2fa",
    "Manage/PersonalData", "Manage/DownloadPersonalData", "Manage/DeletePersonalData"
];
builder.Services.AddRazorPages(options =>
{
    foreach (var sayfa in kapaliSayfalar)
    {
        options.Conventions.AddAreaPageRouteModelConvention("Identity", $"/Account/{sayfa}",
            model => model.Selectors.Clear());
    }
});

// MCP sunucusu: yapay zekâ asistanları Mcp/KlinikAraclari.cs içindeki araçları çağırabilir.
// Stateless: oturum tutulmaz, kullanıcı her istekte token'ından tanınır.
var mcpJson = new JsonSerializerOptions(McpJsonUtilities.DefaultOptions)
{
    // Türkçe harfler \u015F gibi kodlarla değil, olduğu gibi gönderilsin.
    Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
};
builder.Services.AddMcpServer()
    .WithHttpTransport(ayarlar => ayarlar.Stateless = true)
    .WithTools<KlinikAraclari>(mcpJson);

// Swagger: REST API adreslerini listeleyen ve denemeye yarayan sayfa (/swagger).
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
    app.UseSwagger();
    app.UseSwaggerUI();

    // Açılışta veritabanını güncelle, sonra rolleri ve admin hesabını oluştur.
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate();
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// Tarih ve sayılar her bilgisayarda Türkçe biçimde gösterilsin.
app.UseRequestLocalization("tr-TR");

// Sonradan yüklenen fotoğraflar (wwwroot/uploads) için gerekli.
app.UseStaticFiles();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

// Yönetim sayfaları: /Admin (panel), /Admin/Hizmet, /Admin/Veteriner, /Admin/Musaitlik
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// MCP adresi: /mcp. REST API ile aynı yetki kuralı, giriş yapılmamışsa 401 döner.
app.MapMcp("/mcp").RequireAuthorization(Roller.ApiPolitikasi);
// Sunucu sadece POST kullanır. MCP standardına göre GET isteğine 405 dönülür.
app.MapGet("/mcp", () => Results.StatusCode(StatusCodes.Status405MethodNotAllowed))
    .RequireAuthorization(Roller.ApiPolitikasi)
    .ExcludeFromDescription();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
