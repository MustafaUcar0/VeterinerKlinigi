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
        ViewBag.Klinikler = await _context.Klinikler.AsNoTracking()
            .Where(k => k.Aktif).OrderBy(k => k.Ad).ToListAsync();
        ViewBag.Hizmetler = await _context.Hizmetler.AsNoTracking()
            .Include(h => h.Klinik)
            .Where(h => h.Aktif && h.Klinik!.Aktif).OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.Ad).Take(9).ToListAsync();
        ViewBag.Veterinerler = await _context.Veterinerler.AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.UzmanlikAlanlari)
            .Include(v => v.Hizmetler)
            .Where(v => v.Aktif && v.Klinik!.Aktif).OrderBy(v => v.Ad).Take(4).ToListAsync();
        ViewBag.HizmetSayisi = await _context.Hizmetler.CountAsync(h => h.Aktif);
        ViewBag.VeterinerSayisi = await _context.Veterinerler.CountAsync(v => v.Aktif);
        ViewBag.TamamlananRandevu = await _context.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Tamamlandi);
        return View();
    }

    // Klinik hakkında bilgi ve çalışma saatleri
    public async Task<IActionResult> Hakkimizda()
    {
        var klinikler = await _context.Klinikler.AsNoTracking()
            .Include(k => k.CalismaSaatleri)
            .Where(k => k.Aktif).OrderBy(k => k.Ad).ToListAsync();
        return View(klinikler);
    }

    // Veteriner ekibi: uzmanlık alanları ve verdikleri hizmetler (isteğe bağlı klinik süzgeci)
    public async Task<IActionResult> Ekibimiz(int? klinikId)
    {
        var sorgu = _context.Veterinerler.AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.UzmanlikAlanlari)
            .Include(v => v.Hizmetler)
            .Where(v => v.Aktif && v.Klinik!.Aktif);
        if (klinikId != null)
            sorgu = sorgu.Where(v => v.KlinikId == klinikId);

        ViewBag.Klinikler = await _context.Klinikler.AsNoTracking()
            .Where(k => k.Aktif).OrderBy(k => k.Ad).ToListAsync();
        ViewBag.SeciliKlinikId = klinikId;
        return View(await sorgu.OrderBy(v => v.Klinik!.Ad).ThenBy(v => v.Ad).ToListAsync());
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
