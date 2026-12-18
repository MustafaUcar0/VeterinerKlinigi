using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

/// <summary>
/// Admin için Klinik CRUD işlemleri ve her kliniğin haftalık çalışma saatlerinin yönetimi.
/// Hizmetler ve veterinerler bir kliniğe bağlıdır.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class KlinikController : Controller
{
    private readonly ApplicationDbContext _context;

    public KlinikController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Admin/Klinik
    public async Task<IActionResult> Index()
    {
        var klinikler = await _context.Klinikler
            .AsNoTracking()
            .Include(k => k.Hizmetler)
            .Include(k => k.Veterinerler)
            .OrderBy(k => k.Ad)
            .ToListAsync();
        return View(klinikler);
    }

    // GET: Admin/Klinik/Details/1  (bilgiler + çalışma saatleri + hizmet ve veteriner özeti)
    public async Task<IActionResult> Details(int id)
    {
        var klinik = await _context.Klinikler
            .AsNoTracking()
            .Include(k => k.CalismaSaatleri)
            .Include(k => k.Hizmetler)
            .Include(k => k.Veterinerler)
            .FirstOrDefaultAsync(k => k.Id == id);
        if (klinik == null) return NotFound();
        return View(klinik);
    }

    // GET: Admin/Klinik/Create
    public IActionResult Create() => View(new Klinik());

    // POST: Admin/Klinik/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Adres,Telefon,Eposta,Aciklama,Aktif")] Klinik klinik)
    {
        await AdBenzersizMiAsync(klinik);
        if (!ModelState.IsValid) return View(klinik);

        // Yeni klinik varsayılan çalışma saatleriyle açılır; Detay sayfasından değiştirilir.
        foreach (var c in CalismaSaatiSeed.Varsayilan(0)) klinik.CalismaSaatleri.Add(c);
        _context.Klinikler.Add(klinik);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{klinik.Ad} eklendi. Çalışma saatlerini kontrol edebilirsiniz.";
        return RedirectToAction(nameof(Details), new { id = klinik.Id });
    }

    // GET: Admin/Klinik/Edit/1
    public async Task<IActionResult> Edit(int id)
    {
        var klinik = await _context.Klinikler.AsNoTracking().FirstOrDefaultAsync(k => k.Id == id);
        if (klinik == null) return NotFound();
        return View(klinik);
    }

    // POST: Admin/Klinik/Edit/1
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Adres,Telefon,Eposta,Aciklama,Aktif")] Klinik form)
    {
        if (id != form.Id) return NotFound();

        var klinik = await _context.Klinikler.FirstOrDefaultAsync(k => k.Id == id);
        if (klinik == null) return NotFound();

        await AdBenzersizMiAsync(form);
        if (!ModelState.IsValid) return View(form);

        klinik.Ad = form.Ad;
        klinik.Adres = form.Adres?.Trim();
        klinik.Telefon = form.Telefon?.Trim();
        klinik.Eposta = form.Eposta?.Trim();
        klinik.Aciklama = form.Aciklama?.Trim();
        klinik.Aktif = form.Aktif;

        await _context.SaveChangesAsync();
        TempData["Basari"] = $"{klinik.Ad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Admin/Klinik/Delete/1
    public async Task<IActionResult> Delete(int id)
    {
        var klinik = await _context.Klinikler.AsNoTracking().FirstOrDefaultAsync(k => k.Id == id);
        if (klinik == null) return NotFound();

        ViewBag.HizmetSayisi = await _context.Hizmetler.CountAsync(h => h.KlinikId == id);
        ViewBag.VeterinerSayisi = await _context.Veterinerler.CountAsync(v => v.KlinikId == id);
        ViewBag.RandevuSayisi = await RandevuSayisiAsync(id);
        return View(klinik);
    }

    // POST: Admin/Klinik/Delete/1
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var klinik = await _context.Klinikler.FirstOrDefaultAsync(k => k.Id == id);
        if (klinik == null) return NotFound();

        // Randevu geçmişi korunur: kliniğin hizmetlerine ya da veterinerlerine ait randevu varsa silinmez.
        var randevuSayisi = await RandevuSayisiAsync(id);
        if (randevuSayisi > 0)
        {
            TempData["Hata"] = $"{klinik.Ad} kliniğine ait {randevuSayisi} randevu kaydı olduğu için silinemez. " +
                               "Bunun yerine kliniği düzenleyip pasif yapabilirsiniz.";
            return RedirectToAction(nameof(Index));
        }

        // Randevusu olmayan kliniğin veterinerleri (müsaitlikleri ve uzmanlık/hizmet bağlantılarıyla)
        // ve hizmetleri de silinir; çalışma saatleri Cascade ile silinir.
        await using var islem = await _context.Database.BeginTransactionAsync();
        var veterinerler = await _context.Veterinerler.Where(v => v.KlinikId == id).ToListAsync();
        var hizmetler = await _context.Hizmetler.Where(h => h.KlinikId == id).ToListAsync();
        _context.Veterinerler.RemoveRange(veterinerler);
        _context.Hizmetler.RemoveRange(hizmetler);
        _context.Klinikler.Remove(klinik);
        await _context.SaveChangesAsync();
        await islem.CommitAsync();

        TempData["Basari"] = $"{klinik.Ad} silindi" +
            (hizmetler.Count + veterinerler.Count > 0
                ? $" ({hizmetler.Count} hizmet ve {veterinerler.Count} veteriner kaydıyla birlikte)." : ".");
        return RedirectToAction(nameof(Index));
    }

    private Task<int> RandevuSayisiAsync(int klinikId) =>
        _context.Randevular.CountAsync(r => r.Hizmet!.KlinikId == klinikId || r.Veteriner!.KlinikId == klinikId);

    // POST: Admin/Klinik/CalismaSaatleriKaydet
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CalismaSaatleriKaydet(int klinikId, List<CalismaSaatiForm> saatler)
    {
        var klinik = await _context.Klinikler.Include(k => k.CalismaSaatleri)
            .FirstOrDefaultAsync(k => k.Id == klinikId);
        if (klinik == null) return NotFound();

        IActionResult Geri() => RedirectToAction(nameof(Details), new { id = klinikId });

        // Aynı gün iki kez gönderilmişse ya da geçersiz saat aralığı varsa hiçbir şey kaydedilmez
        if (saatler.Select(s => s.Gun).Distinct().Count() != saatler.Count)
        {
            TempData["Hata"] = "Çalışma saatleri geçersiz gönderildi.";
            return Geri();
        }
        var hatali = saatler.FirstOrDefault(s => !s.Kapali && s.KapanisSaati <= s.AcilisSaati);
        if (hatali != null)
        {
            TempData["Hata"] = $"{GunAdi(hatali.Gun)} için kapanış saati açılış saatinden sonra olmalıdır.";
            return Geri();
        }

        foreach (var form in saatler)
        {
            var kayit = klinik.CalismaSaatleri.FirstOrDefault(c => c.Gun == form.Gun);
            if (kayit == null)
            {
                kayit = new CalismaSaati { KlinikId = klinikId, Gun = form.Gun };
                klinik.CalismaSaatleri.Add(kayit);
            }
            kayit.Kapali = form.Kapali;
            kayit.AcilisSaati = form.AcilisSaati;
            kayit.KapanisSaati = form.KapanisSaati;
        }

        await _context.SaveChangesAsync();
        TempData["Basari"] = "Çalışma saatleri kaydedildi.";
        return Geri();
    }

    private static string GunAdi(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi", DayOfWeek.Tuesday => "Salı", DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe", DayOfWeek.Friday => "Cuma", DayOfWeek.Saturday => "Cumartesi",
        _ => "Pazar"
    };

    /// <summary>Klinik adı benzersizdir; çakışmayı hata mesajıyla bildirir.</summary>
    private async Task AdBenzersizMiAsync(Klinik klinik)
    {
        var ad = klinik.Ad?.Trim();
        if (string.IsNullOrEmpty(ad)) return;

        klinik.Ad = ad;
        if (await _context.Klinikler.AnyAsync(k => k.Ad == ad && k.Id != klinik.Id))
            ModelState.AddModelError(nameof(Klinik.Ad), "Bu adla kayıtlı bir klinik zaten var.");
    }
}

/// <summary>Çalışma saatleri formundaki tek bir gün satırı.</summary>
public class CalismaSaatiForm
{
    public DayOfWeek Gun { get; set; }
    public TimeOnly AcilisSaati { get; set; }
    public TimeOnly KapanisSaati { get; set; }
    public bool Kapali { get; set; }
}
