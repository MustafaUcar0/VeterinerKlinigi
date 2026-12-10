// Veteriner Kliniği Randevu ve Hasta Takip Sistemi - uygulama giriş noktası
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;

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

// İlerleyen adımlarda eklenecekler:
// - ASP.NET Core Identity ve roller (Admin, Veteriner, Uye)
// - Servis katmanı (RandevuService vb.)
// - MCP sunucusu (ModelContextProtocol.AspNetCore)

var app = builder.Build();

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
app.UseStatusCodePagesWithReExecute("/Home/Durum", "?kod={0}");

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

app.Run();
