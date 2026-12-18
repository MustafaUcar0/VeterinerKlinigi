using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.Enums;

namespace VeterinerKlinigi.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Karşılama sayfası: hizmetler ve veteriner kadrosu veritabanından listelenir
    public async Task<IActionResult> Index()
    {
        ViewBag.Hizmetler = await _context.Hizmetler.AsNoTracking()
            .Where(h => h.Aktif).OrderBy(h => h.Ad).Take(6).ToListAsync();
        ViewBag.Veterinerler = await _context.Veterinerler.AsNoTracking()
            .Include(v => v.UzmanlikAlanlari)
            .Where(v => v.Aktif).OrderBy(v => v.Ad).Take(4).ToListAsync();
        ViewBag.HizmetSayisi = await _context.Hizmetler.CountAsync(h => h.Aktif);
        ViewBag.VeterinerSayisi = await _context.Veterinerler.CountAsync(v => v.Aktif);
        ViewBag.TamamlananRandevu = await _context.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Tamamlandi);
        return View();
    }

    // Klinik hakkında bilgi ve çalışma saatleri
    public async Task<IActionResult> Hakkimizda()
    {
        var saatler = await _context.CalismaSaatleri.AsNoTracking().ToListAsync();
        // Pazartesi'den Pazar'a sıralı
        var sirali = saatler.OrderBy(c => c.Gun == DayOfWeek.Sunday ? 7 : (int)c.Gun).ToList();
        return View(sirali);
    }

    // UseStatusCodePagesWithReExecute tarafından çağrılır (404, 403 vb.)
    public IActionResult Durum(int kod)
    {
        ViewData["Kod"] = kod;
        ViewData["Mesaj"] = kod switch
        {
            404 => "Aradığınız sayfa bulunamadı.",
            403 => "Bu sayfaya erişim yetkiniz yok.",
            401 => "Bu sayfayı görmek için giriş yapmalısınız.",
            _ => "İsteğiniz işlenirken bir sorun oluştu."
        };
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
