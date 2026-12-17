using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models.Enums;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

/// <summary>
/// Admin ve ilgili veterinerin, tamamlanan randevu için muayene notu yazdığı controller.
/// Yetki ve iş kuralları IRandevuService'tedir.
/// </summary>
[Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
public class MuayeneNotuController : Controller
{
    private readonly IRandevuService _randevuService;

    public MuayeneNotuController(IRandevuService randevuService)
    {
        _randevuService = randevuService;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool AdminMi => User.IsInRole(Roller.Admin);

    // GET: MuayeneNotu/Yaz?randevuId=5  (not varsa düzenleme olarak açılır)
    public async Task<IActionResult> Yaz(int randevuId)
    {
        var randevu = await _randevuService.GetirAsync(randevuId, KullaniciId, AdminMi);
        if (randevu == null) return NotFound();

        if (randevu.Durum != RandevuDurumu.Tamamlandi)
        {
            TempData["Hata"] = "Muayene notu yalnızca tamamlanan randevulara yazılır.";
            return RedirectToAction("Yonetim", "Randevu");
        }

        ViewBag.Randevu = randevu;
        var mevcut = randevu.MuayeneNotu;
        return View(new MuayeneNotuFormViewModel
        {
            RandevuId = randevu.Id,
            Teshis = mevcut?.Teshis ?? string.Empty,
            Tedavi = mevcut?.Tedavi,
            Recete = mevcut?.Recete,
            OlculenKilo = mevcut?.OlculenKilo
        });
    }

    // POST: MuayeneNotu/Yaz
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Yaz(MuayeneNotuFormViewModel model)
    {
        var randevu = await _randevuService.GetirAsync(model.RandevuId, KullaniciId, AdminMi);
        if (randevu == null) return NotFound();

        if (ModelState.IsValid)
        {
            var sonuc = await _randevuService.MuayeneNotuKaydetAsync(model.RandevuId, KullaniciId, AdminMi,
                model.Teshis, model.Tedavi, model.Recete, model.OlculenKilo);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Muayene notu kaydedildi.";
                return RedirectToAction("Details", "Randevu", new { id = model.RandevuId });
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata ?? "Muayene notu kaydedilemedi.");
        }

        ViewBag.Randevu = randevu;
        return View(model);
    }
}
