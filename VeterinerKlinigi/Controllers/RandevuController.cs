using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.Enums;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

/// <summary>
/// Randevu işlemleri. Üyeler randevu alır ve kendi randevularını görür;
/// Admin ve veterinerler randevuları onaylar/reddeder/tamamlar.
/// İş kuralları IRandevuService'tedir; controller yalnızca yetki ve yönlendirme yapar.
/// Her işlemde kullanıcı Id'si oturumdan alınır, URL'deki id'ye güvenilmez.
/// </summary>
[Authorize]
public class RandevuController : Controller
{
    private readonly IRandevuService _randevuService;
    private readonly ApplicationDbContext _context;

    public RandevuController(IRandevuService randevuService, ApplicationDbContext context)
    {
        _randevuService = randevuService;
        _context = context;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool AdminMi => User.IsInRole(Roller.Admin);

    // GET: Randevu  (üyenin kendi randevuları)
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Index(RandevuDurumu? durum)
    {
        ViewBag.SeciliDurum = durum;
        var randevular = await _randevuService.UyeRandevulariAsync(KullaniciId, durum);
        return View(randevular);
    }

    // GET: Randevu/Yonetim  (Admin: tüm randevular, Veteriner: kendi randevuları)
    [Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
    public async Task<IActionResult> Yonetim(RandevuDurumu? durum)
    {
        ViewBag.SeciliDurum = durum;
        var randevular = AdminMi
            ? await _randevuService.TumRandevularAsync(durum)
            : await _randevuService.VeterinerRandevulariAsync(KullaniciId, durum);
        return View(randevular);
    }

    // GET: Randevu/Details/5
    public async Task<IActionResult> Details(int id)
    {
        // Servis sahiplik/yetki kontrolü yapar; yetkisiz ya da olmayan kayıt için null döner.
        var randevu = await _randevuService.GetirAsync(id, KullaniciId, AdminMi);
        if (randevu == null) return NotFound();
        return View(randevu);
    }

    // GET: Randevu/Create
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Create(int? hayvanId)
    {
        var model = new RandevuOlusturViewModel();
        if (hayvanId != null && await KendiHayvanlarim().AnyAsync(h => h.Id == hayvanId))
            model.EvcilHayvanId = hayvanId;

        await ListeleriDoldurAsync(model);
        return View(model);
    }

    // POST: Randevu/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Create(RandevuOlusturViewModel model)
    {
        DateTime baslangic = default;
        if (ModelState.IsValid)
        {
            if (!TimeSpan.TryParseExact(model.Saat, "hh\\:mm", CultureInfo.InvariantCulture, out var saat))
                ModelState.AddModelError(nameof(model.Saat), "Geçersiz saat.");
            else
                baslangic = model.Tarih!.Value.Date + saat;
        }

        if (ModelState.IsValid && baslangic <= DateTime.Now)
            ModelState.AddModelError(nameof(model.Tarih), "Geçmiş bir zamana randevu alınamaz.");

        if (ModelState.IsValid)
        {
            var sonuc = await _randevuService.OlusturAsync(KullaniciId, model.EvcilHayvanId!.Value,
                model.HizmetId!.Value, model.VeterinerId!.Value, baslangic, model.UyeNotu);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Randevu talebiniz alındı. Onay bekliyor.";
                return RedirectToAction(nameof(Details), new { id = sonuc.Randevu!.Id });
            }

            ModelState.AddModelError(string.Empty, sonuc.Hata ?? "Randevu oluşturulamadı.");
        }

        await ListeleriDoldurAsync(model);
        return View(model);
    }

    // GET: Randevu/VeterinerleriGetir?hizmetId=1  (formdaki bağımlı liste için JSON)
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> VeterinerleriGetir(int hizmetId)
    {
        var hizmetKlinikId = await _context.Hizmetler.Where(h => h.Id == hizmetId)
            .Select(h => (int?)h.KlinikId).FirstOrDefaultAsync();
        var liste = await _context.Veterinerler.AsNoTracking()
            .Where(v => v.Aktif && v.KlinikId == hizmetKlinikId && v.Hizmetler.Any(h => h.Id == hizmetId))
            .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
            .Select(v => new { id = v.Id, ad = (v.Unvan + " " + v.Ad + " " + v.Soyad).Trim() })
            .ToListAsync();
        return Json(liste);
    }

    // GET: Randevu/UygunSaatler?veterinerId=1&hizmetId=1&tarih=2026-12-20
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> UygunSaatler(int veterinerId, int hizmetId, DateOnly tarih)
    {
        if (tarih < DateOnly.FromDateTime(DateTime.Today))
            return Json(Array.Empty<string>());

        var saatler = await _randevuService.UygunSaatleriGetirAsync(veterinerId, hizmetId, tarih);
        return Json(saatler.Where(s => s > DateTime.Now).Select(s => s.ToString("HH:mm")));
    }

    // GET: Randevu/Duzenle/5  (üye, onay bekleyen kendi randevusunun zamanını değiştirir)
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Duzenle(int id)
    {
        var randevu = await _randevuService.GetirAsync(id, KullaniciId, false);
        if (randevu?.EvcilHayvan?.SahipId != KullaniciId) return NotFound();

        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Yalnızca onay bekleyen randevular düzenlenebilir.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(DuzenleModeli(randevu));
    }

    // POST: Randevu/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Duzenle(int id, RandevuDuzenleViewModel model)
    {
        var randevu = await _randevuService.GetirAsync(id, KullaniciId, false);
        if (randevu?.EvcilHayvan?.SahipId != KullaniciId) return NotFound();

        DateTime baslangic = default;
        if (ModelState.IsValid)
        {
            if (!TimeSpan.TryParseExact(model.Saat, "hh\\:mm", CultureInfo.InvariantCulture, out var saat))
                ModelState.AddModelError(nameof(model.Saat), "Geçersiz saat.");
            else
                baslangic = model.Tarih!.Value.Date + saat;
        }

        if (ModelState.IsValid)
        {
            var sonuc = await _randevuService.GuncelleAsync(id, KullaniciId, baslangic, model.UyeNotu);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Randevunuz güncellendi. Yeniden onay bekliyor.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata ?? "Randevu güncellenemedi.");
        }

        var gorunum = DuzenleModeli(randevu);
        gorunum.Tarih = model.Tarih;
        gorunum.Saat = model.Saat;
        gorunum.UyeNotu = model.UyeNotu;
        return View(gorunum);
    }

    // GET: Randevu/Sil/5  (silme onay sayfası)
    [Authorize(Roles = $"{Roller.Admin},{Roller.Uye}")]
    public async Task<IActionResult> Sil(int id)
    {
        var randevu = await _randevuService.GetirAsync(id, KullaniciId, AdminMi);
        if (randevu is null) return NotFound();
        if (!AdminMi && (randevu.EvcilHayvan?.SahipId != KullaniciId
                         || randevu.Durum is not (RandevuDurumu.Reddedildi or RandevuDurumu.IptalEdildi)))
        {
            TempData["Hata"] = "Yalnızca reddedilmiş ya da iptal edilmiş randevular silinebilir.";
            return RedirectToAction(nameof(Details), new { id });
        }
        return View(randevu);
    }

    // POST: Randevu/Sil/5
    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Uye}")]
    public async Task<IActionResult> SilOnayla(int id)
    {
        var sonuc = await _randevuService.SilAsync(id, KullaniciId, AdminMi);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Basarili ? "Randevu silindi." : sonuc.Hata;
        return AdminMi ? RedirectToAction(nameof(Yonetim)) : RedirectToAction(nameof(Index));
    }

    private static RandevuDuzenleViewModel DuzenleModeli(Randevu r) => new()
    {
        Id = r.Id,
        HayvanAdi = r.EvcilHayvan?.Ad,
        HizmetId = r.HizmetId,
        HizmetAdi = r.Hizmet?.Ad,
        VeterinerId = r.VeterinerId,
        VeterinerAdi = r.Veteriner?.AdSoyad,
        Tarih = r.BaslangicZamani.Date,
        Saat = r.BaslangicZamani.ToString("HH:mm"),
        MevcutSaat = r.BaslangicZamani.ToString("HH:mm"),
        MevcutTarih = r.BaslangicZamani.ToString("yyyy-MM-dd"),
        UyeNotu = r.UyeNotu
    };

    // POST: Randevu/Iptal/5  (üye kendi randevusunu iptal eder)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await _randevuService.IptalEtAsync(id, KullaniciId);
        Bildir(sonuc, "Randevu iptal edildi.");
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: Randevu/Onayla/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
    public async Task<IActionResult> Onayla(int id)
    {
        var sonuc = await _randevuService.OnaylaAsync(id, KullaniciId, AdminMi);
        Bildir(sonuc, "Randevu onaylandı.");
        return RedirectToAction(nameof(Yonetim));
    }

    // POST: Randevu/Reddet/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
    public async Task<IActionResult> Reddet(int id, string? redNedeni)
    {
        var sonuc = await _randevuService.ReddetAsync(id, KullaniciId, AdminMi, redNedeni);
        Bildir(sonuc, "Randevu reddedildi.");
        return RedirectToAction(nameof(Yonetim));
    }

    // POST: Randevu/Tamamla/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
    public async Task<IActionResult> Tamamla(int id)
    {
        var sonuc = await _randevuService.TamamlaAsync(id, KullaniciId, AdminMi);
        Bildir(sonuc, "Randevu tamamlandı olarak işaretlendi.");
        return RedirectToAction(nameof(Yonetim));
    }

    private IQueryable<EvcilHayvan> KendiHayvanlarim()
    {
        var kullaniciId = KullaniciId;
        return _context.EvcilHayvanlar.Where(h => h.SahipId == kullaniciId);
    }

    private void Bildir(RandevuSonuc sonuc, string basariMesaji)
    {
        if (sonuc.Basarili) TempData["Basari"] = basariMesaji;
        else TempData["Hata"] = sonuc.Hata ?? "İşlem gerçekleştirilemedi.";
    }

    /// <summary>Form listeleri: yalnızca üyenin kendi hayvanları ve aktif hizmetler.</summary>
    private async Task ListeleriDoldurAsync(RandevuOlusturViewModel model)
    {
        var hayvanlar = await KendiHayvanlarim().AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        ViewBag.Hayvanlar = new SelectList(hayvanlar, nameof(EvcilHayvan.Id), nameof(EvcilHayvan.Ad), model.EvcilHayvanId);

        var hizmetler = await _context.Hizmetler.AsNoTracking()
            .Where(h => h.Aktif && h.Klinik!.Aktif).OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.Ad)
            .Select(h => new { h.Id, Metin = h.Klinik!.Ad + " - " + h.Ad + " (" + h.SureDakika + " dk, " + h.Ucret + " TL)" })
            .ToListAsync();
        ViewBag.Klinikler = await _context.Klinikler.AsNoTracking()
            .Where(k => k.Aktif).OrderBy(k => k.Ad).ToListAsync();
        ViewBag.Hizmetler = new SelectList(hizmetler, "Id", "Metin", model.HizmetId);

        if (model.HizmetId != null)
        {
            var hizmetId = model.HizmetId;
            var hizmetKlinikId = await _context.Hizmetler.Where(h => h.Id == hizmetId)
                .Select(h => (int?)h.KlinikId).FirstOrDefaultAsync();
            var vets = await _context.Veterinerler.AsNoTracking()
                .Where(v => v.Aktif && v.KlinikId == hizmetKlinikId && v.Hizmetler.Any(h => h.Id == hizmetId))
                .OrderBy(v => v.Ad)
                .ToListAsync();
            ViewBag.Veterinerler = new SelectList(vets, nameof(Veteriner.Id), nameof(Veteriner.AdSoyad), model.VeterinerId);
        }
        else
        {
            ViewBag.Veterinerler = new SelectList(Array.Empty<Veteriner>(), nameof(Veteriner.Id), nameof(Veteriner.AdSoyad));
        }
    }
}
