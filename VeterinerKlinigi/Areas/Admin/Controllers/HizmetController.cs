using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

/// <summary>Admin için Hizmet CRUD işlemleri (ad, süre, ücret).</summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class HizmetController : Controller
{
    private readonly ApplicationDbContext _context;

    public HizmetController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Admin/Hizmet
    public async Task<IActionResult> Index()
    {
        var hizmetler = await _context.Hizmetler
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .ToListAsync();
        return View(hizmetler);
    }

    // GET: Admin/Hizmet/Create
    public IActionResult Create() => View(new Hizmet());

    // POST: Admin/Hizmet/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Aciklama,SureDakika,Ucret,Aktif")] Hizmet hizmet)
    {
        await AdBenzersizMiAsync(hizmet);

        if (!ModelState.IsValid)
            return View(hizmet);

        _context.Hizmetler.Add(hizmet);
        await _context.SaveChangesAsync();
        TempData["Basari"] = $"{hizmet.Ad} hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Admin/Hizmet/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await _context.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet == null) return NotFound();
        return View(hizmet);
    }

    // POST: Admin/Hizmet/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Aciklama,SureDakika,Ucret,Aktif")] Hizmet form)
    {
        if (id != form.Id) return NotFound();

        var hizmet = await _context.Hizmetler.FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet == null) return NotFound();

        await AdBenzersizMiAsync(form);

        if (!ModelState.IsValid)
            return View(form);

        hizmet.Ad = form.Ad;
        hizmet.Aciklama = form.Aciklama;
        hizmet.SureDakika = form.SureDakika;
        hizmet.Ucret = form.Ucret;
        hizmet.Aktif = form.Aktif;

        await _context.SaveChangesAsync();
        TempData["Basari"] = $"{hizmet.Ad} hizmeti güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Admin/Hizmet/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await _context.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet == null) return NotFound();

        ViewBag.RandevuSayisi = await _context.Randevular.CountAsync(r => r.HizmetId == id);
        return View(hizmet);
    }

    // POST: Admin/Hizmet/Delete/5
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await _context.Hizmetler.FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet == null) return NotFound();

        // Randevu geçmişi korunur: randevusu olan hizmet silinmez, pasife alınabilir.
        if (await _context.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = $"{hizmet.Ad} hizmetine ait randevular olduğu için silinemez. " +
                               "Bunun yerine hizmeti pasif yapabilirsiniz.";
            return RedirectToAction(nameof(Index));
        }

        _context.Hizmetler.Remove(hizmet);
        await _context.SaveChangesAsync();
        TempData["Basari"] = $"{hizmet.Ad} hizmeti silindi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Hizmet adı veritabanında benzersizdir; çakışmayı hata mesajıyla bildirir.</summary>
    private async Task AdBenzersizMiAsync(Hizmet hizmet)
    {
        var ad = hizmet.Ad?.Trim();
        if (string.IsNullOrEmpty(ad)) return;

        hizmet.Ad = ad;
        if (await _context.Hizmetler.AnyAsync(h => h.Ad == ad && h.Id != hizmet.Id))
            ModelState.AddModelError(nameof(Hizmet.Ad), "Bu adla kayıtlı bir hizmet zaten var.");
    }
}
