// Veteriner Kliniği Randevu ve Hasta Takip Sistemi - uygulama giriş noktası
var builder = WebApplication.CreateBuilder(args);

// MVC (controller + view) servisleri
builder.Services.AddControllersWithViews();

// İlerleyen adımlarda eklenecekler:
// - ApplicationDbContext (EF Core + SQLite, bağlantı dizesi: "DefaultConnection")
// - ASP.NET Core Identity ve roller (Admin, Veteriner, Uye)
// - Servis katmanı (RandevuService vb.)
// - MCP sunucusu (ModelContextProtocol.AspNetCore)

var app = builder.Build();

if (!app.Environment.IsDevelopment())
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
