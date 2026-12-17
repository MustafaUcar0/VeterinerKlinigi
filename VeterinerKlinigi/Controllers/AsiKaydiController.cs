using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

/// <summary>
/// Üyenin kendi evcil hayvanlarına ait aşı kayıtlarını yönettiği controller (aşı takvimi).
/// Tüm sorgular oturumdaki kullanıcının Id'siyle filtrelenir; URL'deki id değiştirilse
/// bile başkasının aşı kaydı görüntülenemez ya da değiştirilemez.
/// </summary>
[Authorize(Roles = Roller.Uye)]
public class AsiKaydiController : Controller
{
    private readonly ApplicationDbContext _context;

    public AsiKaydiController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    private IQueryable<EvcilHayvan> KendiHayvanlarim()
    {
        var kullaniciId = KullaniciId;
        return _context.EvcilHayvanlar.Where(h => h.SahipId == kullaniciId);
    }

    private IQueryable<AsiKaydi> KendiAsilarim()
    {
        var kullaniciId = KullaniciId;
        return _context.AsiKayitlari.Where(a => a.EvcilHayvan!.SahipId == kullaniciId);
    }

    private async Task HayvanlariDoldurAsync(int? seciliId = null)
    {
        var hayvanlar = await KendiHayvanlarim().AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        ViewBag.Hayvanlar = new SelectList(hayvanlar, nameof(EvcilHayvan.Id), nameof(EvcilHayvan.Ad), seciliId);
    }

    // GET: AsiKaydi?hayvanId=3
    public async Task<IActionResult> Index(int? hayvanId)
    {
        IQueryable<AsiKaydi> sorgu = KendiAsilarim().Include(a => a.EvcilHayvan).AsNoTracking();
        if (hayvanId != null)
            sorgu = sorgu.Where(a => a.EvcilHayvanId == hayvanId);

        var asilar = await sorgu.OrderByDescending(a => a.UygulamaTarihi).ToListAsync();
        await HayvanlariDoldurAsync(hayvanId);
        ViewBag.SeciliHayvanId = hayvanId;
        return View(asilar);
    }

    // GET: AsiKaydi/Create?hayvanId=3
    public async Task<IActionResult> Create(int? hayvanId)
    {
        var asi = new AsiKaydi { UygulamaTarihi = DateOnly.FromDateTime(DateTime.Today) };
        if (hayvanId != null && await KendiHayvanlarim().AnyAsync(h => h.Id == hayvanId))
            asi.EvcilHayvanId = hayvanId.Value;

        await HayvanlariDoldurAsync(hayvanId);
        return View(asi);
    }

    // POST: AsiKaydi/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("EvcilHayvanId,AsiAdi,UygulamaTarihi,SonrakiDozTarihi,Notlar")] AsiKaydi asi)
    {
        // Aşı yalnızca üyenin kendi hayvanına eklenebilir
        if (!await KendiHayvanlarim().AnyAsync(h => h.Id == asi.EvcilHayvanId))
            ModelState.AddModelError(nameof(AsiKaydi.EvcilHayvanId), "Seçilen evcil hayvan size ait değil.");

        if (!ModelState.IsValid)
        {
            await HayvanlariDoldurAsync(asi.EvcilHayvanId);
            return View(asi);
        }

        _context.AsiKayitlari.Add(asi);
        await _context.SaveChangesAsync();
        TempData["Basari"] = $"{asi.AsiAdi} aşı kaydı eklendi.";
        return RedirectToAction(nameof(Index), new { hayvanId = asi.EvcilHayvanId });
    }

    // GET: AsiKaydi/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var asi = await KendiAsilarim().Include(a => a.EvcilHayvan).AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
        if (asi == null) return NotFound();
        return View(asi);
    }

    // POST: AsiKaydi/Edit/5
    [HttpPost, ActionName(nameof(Edit)), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPost(int id)
    {
        var asi = await KendiAsilarim().Include(a => a.EvcilHayvan).FirstOrDefaultAsync(a => a.Id == id);
        if (asi == null) return NotFound();

        // Hayvan değiştirilemez; yalnızca izin verilen alanlar güncellenir
        var guncellendi = await TryUpdateModelAsync(asi, string.Empty,
            a => a.AsiAdi, a => a.UygulamaTarihi, a => a.SonrakiDozTarihi, a => a.Notlar);
        if (!guncellendi || !ModelState.IsValid) return View(asi);

        await _context.SaveChangesAsync();
        TempData["Basari"] = $"{asi.AsiAdi} aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index), new { hayvanId = asi.EvcilHayvanId });
    }

    // GET: AsiKaydi/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var asi = await KendiAsilarim().Include(a => a.EvcilHayvan).AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
        if (asi == null) return NotFound();
        return View(asi);
    }

    // POST: AsiKaydi/Delete/5
    [HttpPost, ActionName(nameof(Delete)), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var asi = await KendiAsilarim().FirstOrDefaultAsync(a => a.Id == id);
        if (asi == null) return NotFound();

        var hayvanId = asi.EvcilHayvanId;
        _context.AsiKayitlari.Remove(asi);
        await _context.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Index), new { hayvanId });
    }
}
