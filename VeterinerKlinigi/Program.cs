// Veteriner Kliniği Randevu ve Hasta Takip Sistemi - uygulama giriş noktası
using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Mcp;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

// Tarih ve metinler Türkçe; ondalık ayırıcı ise nokta. Tarayıcının sayı alanları değeri
// noktayla gönderdiği için aksi halde Türkçe Windows'ta "12.5" değeri 125 okunur.
var kultur = (CultureInfo)CultureInfo.GetCultureInfo("tr-TR").Clone();
kultur.NumberFormat.NumberDecimalSeparator = ".";
kultur.NumberFormat.NumberGroupSeparator = ",";
kultur.NumberFormat.CurrencyDecimalSeparator = ".";
kultur.NumberFormat.CurrencyGroupSeparator = ",";
CultureInfo.DefaultThreadCurrentCulture = kultur;
CultureInfo.DefaultThreadCurrentUICulture = kultur;
CultureInfo.CurrentCulture = kultur;
CultureInfo.CurrentUICulture = kultur;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı: EF Core + SQLite. Bağlantı dizesi appsettings.json'daki
// "DefaultConnection" değeridir (SQLite dosyası; parola içermez).
var baglantiDizesi = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("'DefaultConnection' bağlantı dizesi bulunamadı.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(baglantiDizesi));

// Geliştirme ortamında EF Core hatalarını ve bekleyen migration'ları gösterir
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// MVC (controller + view) servisleri
builder.Services.AddControllersWithViews();

// Servis katmanı: MVC, REST API ve MCP aynı servisi kullanır
builder.Services.AddScoped<IRandevuService, RandevuService>();

// Identity ve roller (Admin, Veteriner, Uye). Ödevdeki "sau" şifresi kullanılabilsin
// diye şifre kuralları gevşetildi.
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 3;
        options.Password.RequiredUniqueChars = 1;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// API ve MCP istekleri (/api, /mcp) yetkisiz olduğunda giriş sayfasına yönlendirilmez; 401/403 döner
builder.Services.ConfigureApplicationCookie(secenekler =>
{
    secenekler.LoginPath = "/Account/Login";
    secenekler.AccessDeniedPath = "/Account/AccessDenied";
    secenekler.Events.OnRedirectToLogin = baglam =>
    {
        if (baglam.Request.Path.StartsWithSegments("/api") || baglam.Request.Path.StartsWithSegments("/mcp"))
            baglam.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            baglam.Response.Redirect(baglam.RedirectUri);
        return Task.CompletedTask;
    };
    secenekler.Events.OnRedirectToAccessDenied = baglam =>
    {
        if (baglam.Request.Path.StartsWithSegments("/api") || baglam.Request.Path.StartsWithSegments("/mcp"))
            baglam.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            baglam.Response.Redirect(baglam.RedirectUri);
        return Task.CompletedTask;
    };
});

// MVC çerez ile çalışır; MCP istemcileri ise Bearer token kullanır
builder.Services.AddAuthentication()
    .AddBearerToken(IdentityConstants.BearerScheme);

// MCP sunucusu: araçlar giriş yapan kullanıcıyı HttpContext üzerinden tanır
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<RandevuMcpAraclari>();

var app = builder.Build();

// Açılışta veritabanını güncelle; rolleri, admin hesabını ve çalışma saatlerini oluştur
using (var kapsam = app.Services.CreateScope())
{
    var db = kapsam.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (db.Database.GetMigrations().Any())
    {
        await db.Database.MigrateAsync();
        await IdentitySeed.BaslatAsync(kapsam.ServiceProvider, app.Configuration);
        await DemoVeriSeed.BaslatAsync(db);
        await CalismaSaatiSeed.BaslatAsync(db);
    }
    else
    {
        // Migration henüz oluşturulmadıysa uygulama yine de çalışsın diye tablolar doğrudan oluşturulur.
        // Teslimden önce 'dotnet ef migrations add IlkKurulum' çalıştırılmalıdır (README'ye bakın).
        app.Logger.LogWarning("Migration bulunamadı; veritabanı EnsureCreated ile oluşturuluyor. " +
                              "Önce 'dotnet ef migrations add IlkKurulum' çalıştırın.");
        await db.Database.EnsureCreatedAsync();
        await IdentitySeed.BaslatAsync(kapsam.ServiceProvider, app.Configuration);
        await DemoVeriSeed.BaslatAsync(db);
        await CalismaSaatiSeed.BaslatAsync(db);
    }
}

if (app.Environment.IsDevelopment())
{
    // Uygulanmamış migration varsa tarayıcıdan uygulanabilmesini sağlar
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// 404 gibi durum kodları için kullanıcı dostu hata sayfası
// /api ve /mcp uçlarında HTML yerine boş gövde (veya denetleyicinin JSON yanıtı) kalır
app.UseWhen(
    ctx => !ctx.Request.Path.StartsWithSegments("/api") && !ctx.Request.Path.StartsWithSegments("/mcp"),
    kol => kol.UseStatusCodePagesWithReExecute("/Home/Durum", "?kod={0}"));

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Admin paneli için Area rotası (Areas/Admin ileride eklenecek)
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// MCP için token alma ucu: e-posta ve şifre ile giriş yapılır, dönen accessToken
// isteklerde "Authorization: Bearer <token>" başlığıyla gönderilir
app.MapPost("/api/kimlik/giris", async (GirisIstegi istek, SignInManager<ApplicationUser> girisYoneticisi) =>
{
    girisYoneticisi.AuthenticationScheme = IdentityConstants.BearerScheme;
    var sonuc = await girisYoneticisi.PasswordSignInAsync(istek.Eposta, istek.Sifre,
        isPersistent: false, lockoutOnFailure: true);
    return sonuc.Succeeded ? Results.Empty : Results.Unauthorized();
});

// MCP ucu yetkilendirmeyle korunur: harici MCP istemcileri Bearer token, sitedeki
// "Yapay Zekâ Asistanı" sayfası ise oturum çerezi ile bağlanır. Araçlar yalnızca
// giriş yapmış kullanıcının kendi verisini döndürür.
app.MapMcp("/mcp")
    .RequireAuthorization(politika => politika
        .AddAuthenticationSchemes(IdentityConstants.BearerScheme, IdentityConstants.ApplicationScheme)
        .RequireAuthenticatedUser());

app.Run();

record GirisIstegi(string Eposta, string Sifre);
