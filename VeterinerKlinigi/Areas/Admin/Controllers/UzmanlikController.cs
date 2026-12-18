using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

/// <summary>
/// Admin için uzmanlık alanı CRUD işlemleri (küçük hayvan, egzotik hayvan, cerrahi, dermatoloji vb.).
/// Veterinerlere bu alanlar Veteriner formundan atanır.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class UzmanlikController : Controller
{
    private readonly ApplicationDbContext _context;

    public UzmanlikController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Admin/Uzmanlik
    public async Task<IActionResult> Index()
    {
        var liste = await _context.UzmanlikAlanlari
            .AsNoTracking()
            .Include(u => u.Veterinerler)
            .OrderBy(u => u.Ad)
            .ToListAsync();
        return View(liste);
    }

    // GET: Admin/Uzmanlik/Create
    public IActionResult Create() => View(new UzmanlikAlani());

    // POST: Admin/Uzmanlik/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Aciklama")] UzmanlikAlani uzmanlik)
    {
        await AdBenzersizMiAsync(uzmanlik);
        if (!ModelState.IsValid) return View(uzmanlik);

        _context.UzmanlikAlanlari.Add(uzmanlik);
        await _context.SaveChangesAsync();
        TempData["Basari"] = $"{uzmanlik.Ad} uzmanlık alanı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Admin/Uzmanlik/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var uzmanlik = await _context.UzmanlikAlanlari.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        if (uzmanlik == null) return NotFound();
        return View(uzmanlik);
    }

    // POST: Admin/Uzmanlik/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Aciklama")] UzmanlikAlani form)
    {
        if (id != form.Id) return NotFound();

        var uzmanlik = await _context.UzmanlikAlanlari.FirstOrDefaultAsync(u => u.Id == id);
        if (uzmanlik == null) return NotFound();

        await AdBenzersizMiAsync(form);
        if (!ModelState.IsValid) return View(form);

        uzmanlik.Ad = form.Ad;
        uzmanlik.Aciklama = form.Aciklama?.Trim();
        await _context.SaveChangesAsync();
        TempData["Basari"] = $"{uzmanlik.Ad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Admin/Uzmanlik/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var uzmanlik = await _context.UzmanlikAlanlari.AsNoTracking()
            .Include(u => u.Veterinerler)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (uzmanlik == null) return NotFound();
        return View(uzmanlik);
    }

    // POST: Admin/Uzmanlik/Delete/5
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var uzmanlik = await _context.UzmanlikAlanlari.FirstOrDefaultAsync(u => u.Id == id);
        if (uzmanlik == null) return NotFound();

        // Veterinerlerle çoka-çok bağlantı satırları silinir; veteriner kayıtları korunur.
        _context.UzmanlikAlanlari.Remove(uzmanlik);
        await _context.SaveChangesAsync();
        TempData["Basari"] = $"{uzmanlik.Ad} uzmanlık alanı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task AdBenzersizMiAsync(UzmanlikAlani uzmanlik)
    {
        var ad = uzmanlik.Ad?.Trim();
        if (string.IsNullOrEmpty(ad)) return;

        uzmanlik.Ad = ad;
        if (await _context.UzmanlikAlanlari.AnyAsync(u => u.Ad == ad && u.Id != uzmanlik.Id))
            ModelState.AddModelError(nameof(UzmanlikAlani.Ad), "Bu adla kayıtlı bir uzmanlık alanı zaten var.");
    }
}
