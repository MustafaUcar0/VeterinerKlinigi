using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Areas.Admin.ViewModels;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

/// <summary>
/// Admin için Veteriner CRUD işlemleri. Veterinerin uzmanlık alanları ve
/// verebildiği hizmetler formdan seçilir; haftalık müsaitlik saatleri detay sayfasından yönetilir.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class VeterinerController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;

    public VeterinerController(ApplicationDbContext context, UserManager<ApplicationUser> kullaniciYoneticisi)
    {
        _context = context;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    // GET: Admin/Veteriner
    public async Task<IActionResult> Index()
    {
        var veterinerler = await _context.Veterinerler
            .AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.UzmanlikAlanlari)
            .Include(v => v.Hizmetler)
            .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
            .ToListAsync();
        return View(veterinerler);
    }

    // GET: Admin/Veteriner/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var veteriner = await _context.Veterinerler
            .AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.UzmanlikAlanlari)
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();
        return View(veteriner);
    }

    // GET: Admin/Veteriner/Create
    public async Task<IActionResult> Create()
    {
        var model = new VeterinerFormViewModel();
        await SecenekleriDoldurAsync(model);
        return View(model);
    }

    // POST: Admin/Veteriner/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerFormViewModel model)
    {
        await KlinikKurallariniDenetleAsync(model);
        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(model);
            return View(model);
        }

        var veteriner = new Veteriner();
        await FormdanUygulaAsync(veteriner, model);
        _context.Veterinerler.Add(veteriner);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{veteriner.AdSoyad} eklendi. Şimdi müsaitlik saatlerini tanımlayabilirsiniz.";
        return RedirectToAction(nameof(Details), new { id = veteriner.Id });
    }

    // GET: Admin/Veteriner/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var veteriner = await _context.Veterinerler
            .AsNoTracking()
            .Include(v => v.UzmanlikAlanlari)
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        var model = new VeterinerFormViewModel
        {
            Id = veteriner.Id,
            KlinikId = veteriner.KlinikId,
            Ad = veteriner.Ad,
            Soyad = veteriner.Soyad,
            Unvan = veteriner.Unvan,
            Telefon = veteriner.Telefon,
            Eposta = veteriner.Eposta,
            Biyografi = veteriner.Biyografi,
            Aktif = veteriner.Aktif,
            SeciliHizmetIdleri = veteriner.Hizmetler.Select(h => h.Id).ToList(),
            SeciliUzmanlikIdleri = veteriner.UzmanlikAlanlari.Select(u => u.Id).ToList()
        };
        await SecenekleriDoldurAsync(model);
        return View(model);
    }

    // POST: Admin/Veteriner/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinerFormViewModel model)
    {
        if (id != model.Id) return NotFound();

        var veteriner = await _context.Veterinerler
            .Include(v => v.UzmanlikAlanlari)
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        await KlinikKurallariniDenetleAsync(model);
        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(model);
            return View(model);
        }

        await FormdanUygulaAsync(veteriner, model);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{veteriner.AdSoyad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Admin/Veteriner/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var veteriner = await _context.Veterinerler.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        ViewBag.RandevuSayisi = await _context.Randevular.CountAsync(r => r.VeterinerId == id);
        return View(veteriner);
    }

    // POST: Admin/Veteriner/Delete/5
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var veteriner = await _context.Veterinerler.FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        // Randevu geçmişi korunur: randevusu olan veteriner silinmez, pasife alınabilir.
        if (await _context.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = $"{veteriner.AdSoyad} adına kayıtlı randevular olduğu için silinemez. " +
                               "Bunun yerine pasif yapabilirsiniz.";
            return RedirectToAction(nameof(Index));
        }

        _context.Veterinerler.Remove(veteriner);
        await _context.SaveChangesAsync();
        TempData["Basari"] = $"{veteriner.AdSoyad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // POST: Admin/Veteriner/HesapOlustur
    // Veterinerin kendi randevularını yönetebilmesi için "Veteriner" rolünde giriş hesabı açar.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HesapOlustur(int veterinerId, string? eposta, string? sifre)
    {
        var veteriner = await _context.Veterinerler.FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (veteriner == null) return NotFound();

        IActionResult Geri() => RedirectToAction(nameof(Details), new { id = veterinerId });

        if (veteriner.KullaniciId != null)
        {
            TempData["Hata"] = "Bu veterinerin zaten bir giriş hesabı var.";
            return Geri();
        }

        eposta = eposta?.Trim();
        if (string.IsNullOrEmpty(eposta) || !new EmailAddressAttribute().IsValid(eposta) || string.IsNullOrEmpty(sifre))
        {
            TempData["Hata"] = "Geçerli bir e-posta ve şifre giriniz.";
            return Geri();
        }

        // Var olan bir hesap (ör. bir üye) veterinere bağlanmaz
        if (await _kullaniciYoneticisi.FindByEmailAsync(eposta) != null)
        {
            TempData["Hata"] = "Bu e-posta adresiyle kayıtlı bir kullanıcı zaten var.";
            return Geri();
        }

        var kullanici = new ApplicationUser
        {
            UserName = eposta,
            Email = eposta,
            EmailConfirmed = true,
            Ad = veteriner.Ad,
            Soyad = veteriner.Soyad
        };

        var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, sifre);
        if (!sonuc.Succeeded)
        {
            TempData["Hata"] = string.Join(" ", sonuc.Errors.Select(e => e.Description));
            return Geri();
        }

        await _kullaniciYoneticisi.AddToRoleAsync(kullanici, Roller.Veteriner);
        veteriner.KullaniciId = kullanici.Id;
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{veteriner.AdSoyad} için giriş hesabı oluşturuldu.";
        return Geri();
    }

    // POST: Admin/Veteriner/MusaitlikEkle
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(int veterinerId, DayOfWeek gun, TimeOnly baslangic, TimeOnly bitis)
    {
        if (!await _context.Veterinerler.AnyAsync(v => v.Id == veterinerId)) return NotFound();

        if (bitis <= baslangic)
        {
            TempData["Hata"] = "Bitiş saati başlangıç saatinden sonra olmalıdır.";
            return RedirectToAction(nameof(Details), new { id = veterinerId });
        }

        // Aynı günde kesişen bir aralık varsa eklenmez
        var kesisiyor = await _context.Musaitlikler.AnyAsync(m =>
            m.VeterinerId == veterinerId && m.Gun == gun &&
            m.BaslangicSaati < bitis && baslangic < m.BitisSaati);
        if (kesisiyor)
        {
            TempData["Hata"] = "Bu saat aralığı aynı günde tanımlı başka bir aralıkla çakışıyor.";
            return RedirectToAction(nameof(Details), new { id = veterinerId });
        }

        _context.Musaitlikler.Add(new Musaitlik
        {
            VeterinerId = veterinerId,
            Gun = gun,
            BaslangicSaati = baslangic,
            BitisSaati = bitis
        });
        await _context.SaveChangesAsync();
        TempData["Basari"] = "Müsaitlik aralığı eklendi.";
        return RedirectToAction(nameof(Details), new { id = veterinerId });
    }

    // POST: Admin/Veteriner/MusaitlikSil
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id)
    {
        var musaitlik = await _context.Musaitlikler.FirstOrDefaultAsync(m => m.Id == id);
        if (musaitlik == null) return NotFound();

        var veterinerId = musaitlik.VeterinerId;
        _context.Musaitlikler.Remove(musaitlik);
        await _context.SaveChangesAsync();
        TempData["Basari"] = "Müsaitlik aralığı silindi.";
        return RedirectToAction(nameof(Details), new { id = veterinerId });
    }

    /// <summary>
    /// Klinik mevcut olmalı ve seçilen hizmetlerin hepsi o kliniğe ait olmalıdır
    /// (veteriner yalnızca çalıştığı kliniğin hizmetlerini verebilir).
    /// </summary>
    private async Task KlinikKurallariniDenetleAsync(VeterinerFormViewModel model)
    {
        if (!await _context.Klinikler.AnyAsync(k => k.Id == model.KlinikId))
        {
            ModelState.AddModelError(nameof(model.KlinikId), "Geçerli bir klinik seçiniz.");
            return;
        }

        var baskaKlinik = await _context.Hizmetler
            .Where(h => model.SeciliHizmetIdleri.Contains(h.Id) && h.KlinikId != model.KlinikId)
            .Select(h => h.Ad)
            .ToListAsync();
        if (baskaKlinik.Count > 0)
            ModelState.AddModelError(nameof(model.SeciliHizmetIdleri),
                $"Şu hizmetler seçilen kliniğe ait değil: {string.Join(", ", baskaKlinik)}.");
    }

    /// <summary>Formdaki hizmet ve uzmanlık listelerini doldurur.</summary>
    private async Task SecenekleriDoldurAsync(VeterinerFormViewModel model)
    {
        model.Klinikler = await _context.Klinikler.AsNoTracking()
            .OrderBy(k => k.Ad)
            .Select(k => new SelectListItem(k.Ad, k.Id.ToString()))
            .ToListAsync();
        var hizmetler = await _context.Hizmetler.AsNoTracking()
            .Include(h => h.Klinik)
            .OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.Ad)
            .ToListAsync();
        model.Hizmetler = hizmetler
            .Select(h => new SelectListItem($"{h.Klinik!.Ad} - {h.Ad}", h.Id.ToString()))
            .ToList();
        model.HizmetKlinikleri = hizmetler.ToDictionary(h => h.Id, h => h.KlinikId);
        model.UzmanlikAlanlari = await _context.UzmanlikAlanlari.AsNoTracking()
            .OrderBy(u => u.Ad)
            .Select(u => new SelectListItem(u.Ad, u.Id.ToString()))
            .ToListAsync();
    }

    /// <summary>Form verisini veteriner kaydına uygular (alanlar, hizmetler, uzmanlıklar).</summary>
    private async Task FormdanUygulaAsync(Veteriner veteriner, VeterinerFormViewModel model)
    {
        veteriner.KlinikId = model.KlinikId;
        veteriner.Ad = model.Ad.Trim();
        veteriner.Soyad = model.Soyad.Trim();
        veteriner.Unvan = model.Unvan?.Trim();
        veteriner.Telefon = model.Telefon?.Trim();
        veteriner.Eposta = model.Eposta?.Trim();
        veteriner.Biyografi = model.Biyografi?.Trim();
        veteriner.Aktif = model.Aktif;

        // Seçilen hizmetler (yalnızca var olan Id'ler alınır)
        var hizmetler = await _context.Hizmetler
            .Where(h => model.SeciliHizmetIdleri.Contains(h.Id))
            .ToListAsync();
        veteriner.Hizmetler.Clear();
        foreach (var h in hizmetler) veteriner.Hizmetler.Add(h);

        // Seçilen mevcut uzmanlık alanları
        var uzmanliklar = await _context.UzmanlikAlanlari
            .Where(u => model.SeciliUzmanlikIdleri.Contains(u.Id))
            .ToListAsync();

        // Virgülle yazılan yeni alanlar: varsa mevcut olanı kullan, yoksa oluştur
        var yeniAdlar = (model.YeniUzmanliklar ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(ad => ad.Length >= 2)
            .Distinct(StringComparer.CurrentCultureIgnoreCase);
        foreach (var ad in yeniAdlar)
        {
            var kayit = await _context.UzmanlikAlanlari.FirstOrDefaultAsync(u => u.Ad == ad)
                        ?? new UzmanlikAlani { Ad = ad.Length > 100 ? ad[..100] : ad };
            if (!uzmanliklar.Contains(kayit)) uzmanliklar.Add(kayit);
        }

        veteriner.UzmanlikAlanlari.Clear();
        foreach (var u in uzmanliklar) veteriner.UzmanlikAlanlari.Add(u);
    }
}
