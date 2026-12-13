using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

/// <summary>
/// Üyenin (hayvan sahibinin) kendi evcil hayvanlarını yönettiği controller.
/// Her sorgu giriş yapmış kullanıcının Id'si ile filtrelenir; böylece URL'deki
/// id değiştirilse bile başka bir üyenin hayvanı görüntülenemez veya değiştirilemez.
/// </summary>
[Authorize(Roles = Roller.Uye)]
public class EvcilHayvanController : Controller
{
    private readonly ApplicationDbContext _context;

    public EvcilHayvanController(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>Giriş yapmış kullanıcının Id'si (Identity NameIdentifier claim'i).</summary>
    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    /// <summary>Sadece giriş yapmış üyenin hayvanlarını döndüren temel sorgu.</summary>
    private IQueryable<EvcilHayvan> KendiHayvanlarim()
    {
        var kullaniciId = KullaniciId;
        return _context.EvcilHayvanlar.Where(h => h.SahipId == kullaniciId);
    }

    // GET: EvcilHayvan
    public async Task<IActionResult> Index()
    {
        var hayvanlar = await KendiHayvanlarim()
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .ToListAsync();

        return View(hayvanlar);
    }

    // GET: EvcilHayvan/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var hayvan = await KendiHayvanlarim()
            .AsNoTracking()
            .Include(h => h.AsiKayitlari.OrderByDescending(a => a.UygulamaTarihi))
            .Include(h => h.Randevular)
                .ThenInclude(r => r.Hizmet)
            .Include(h => h.Randevular)
                .ThenInclude(r => r.Veteriner)
            .FirstOrDefaultAsync(h => h.Id == id);

        // Başkasına ait ya da olmayan kayıt için aynı sonuç döner (varlığı sızdırılmaz).
        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

    // GET: EvcilHayvan/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: EvcilHayvan/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Ad,Tur,Irk,Cinsiyet,DogumTarihi,Kilo,Notlar")] EvcilHayvan hayvan)
    {
        // Sahip formdan alınmaz; giriş yapmış kullanıcıdan atanır.
        ModelState.Remove(nameof(EvcilHayvan.SahipId));
        hayvan.SahipId = KullaniciId;

        if (!ModelState.IsValid) return View(hayvan);

        _context.EvcilHayvanlar.Add(hayvan);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{hayvan.Ad} kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: EvcilHayvan/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var hayvan = await KendiHayvanlarim()
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

    // POST: EvcilHayvan/Edit/5
    [HttpPost, ActionName(nameof(Edit))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPost(int? id)
    {
        if (id == null) return NotFound();

        // Kayıt önce sahiplik filtresiyle veritabanından okunur; formdan gelen
        // id başkasına aitse kayıt bulunamaz ve hiçbir değişiklik yapılmaz.
        var hayvan = await KendiHayvanlarim().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        // Yalnızca izin verilen alanlar güncellenir (SahipId değiştirilemez).
        var guncellendi = await TryUpdateModelAsync(hayvan, string.Empty,
            h => h.Ad, h => h.Tur, h => h.Irk, h => h.Cinsiyet,
            h => h.DogumTarihi, h => h.Kilo, h => h.Notlar);

        if (!guncellendi || !ModelState.IsValid) return View(hayvan);

        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{hayvan.Ad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: EvcilHayvan/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var hayvan = await KendiHayvanlarim()
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

    // POST: EvcilHayvan/Delete/5
    [HttpPost, ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await KendiHayvanlarim().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        // Randevu geçmişi korunur (DbContext'te Restrict): randevusu olan hayvan silinemez.
        var randevusuVar = await _context.Randevular.AnyAsync(r => r.EvcilHayvanId == id);
        if (randevusuVar)
        {
            TempData["Hata"] = $"{hayvan.Ad} adına kayıtlı randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Aşı kayıtları DbContext'teki Cascade ayarı ile birlikte silinir.
        _context.EvcilHayvanlar.Remove(hayvan);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }
}
