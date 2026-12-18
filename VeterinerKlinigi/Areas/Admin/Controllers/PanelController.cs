using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Areas.Admin.ViewModels;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models.Enums;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

/// <summary>Admin paneli ana sayfası: kliniğe ait özet sayılar.</summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class PanelController : Controller
{
    private readonly ApplicationDbContext _context;

    public PanelController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Admin/Panel
    public async Task<IActionResult> Index()
    {
        var bugun = DateTime.Today;

        var model = new PanelOzetViewModel
        {
            KlinikSayisi = await _context.Klinikler.CountAsync(),
            UzmanlikSayisi = await _context.UzmanlikAlanlari.CountAsync(),
            HizmetSayisi = await _context.Hizmetler.CountAsync(),
            VeterinerSayisi = await _context.Veterinerler.CountAsync(),
            BekleyenRandevuSayisi = await _context.Randevular
                .CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
            BugunkuRandevuSayisi = await _context.Randevular
                .CountAsync(r => r.BaslangicZamani >= bugun
                              && r.BaslangicZamani < bugun.AddDays(1)
                              && r.Durum == RandevuDurumu.Onaylandi)
        };

        return View(model);
    }

    // GET: Admin/Panel/Veritabani  (yalnızca görüntüleme: kullanıcılar ve tüm tablolar)
    public async Task<IActionResult> Veritabani()
    {
        var kullanicilar = await (
            from u in _context.Users
            select new VeritabaniKullanici
            {
                Id = u.Id,
                AdSoyad = u.Ad + " " + u.Soyad,
                Eposta = u.Email ?? "",
                KayitTarihi = u.KayitTarihi,
                Roller = (from ur in _context.UserRoles
                          join r in _context.Roles on ur.RoleId equals r.Id
                          where ur.UserId == u.Id
                          select r.Name).ToList(),
                HayvanSayisi = _context.EvcilHayvanlar.Count(h => h.SahipId == u.Id)
            })
            .OrderBy(k => k.KayitTarihi)
            .ToListAsync();

        var model = new VeritabaniViewModel
        {
            Kullanicilar = kullanicilar,
            TabloSayilari = new List<KeyValuePair<string, int>>
            {
                new("Kullanıcılar (AspNetUsers)", kullanicilar.Count),
                new("Klinikler", await _context.Klinikler.CountAsync()),
                new("Hizmetler", await _context.Hizmetler.CountAsync()),
                new("Veterinerler", await _context.Veterinerler.CountAsync()),
                new("Uzmanlık alanları", await _context.UzmanlikAlanlari.CountAsync()),
                new("Müsaitlikler", await _context.Musaitlikler.CountAsync()),
                new("Çalışma saatleri", await _context.CalismaSaatleri.CountAsync()),
                new("Evcil hayvanlar", await _context.EvcilHayvanlar.CountAsync()),
                new("Aşı kayıtları", await _context.AsiKayitlari.CountAsync()),
                new("Randevular", await _context.Randevular.CountAsync()),
                new("Muayene notları", await _context.MuayeneNotlari.CountAsync())
            },
            Hayvanlar = await _context.EvcilHayvanlar.Include(h => h.Sahip)
                .OrderBy(h => h.Id).ToListAsync(),
            Asilar = await _context.AsiKayitlari.Include(a => a.EvcilHayvan)
                .OrderBy(a => a.Id).ToListAsync(),
            Randevular = await _context.Randevular
                .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
                .Include(r => r.Hizmet).Include(r => r.Veteriner)
                .OrderByDescending(r => r.BaslangicZamani).ToListAsync(),
            Notlar = await _context.MuayeneNotlari
                .Include(n => n.Randevu).ThenInclude(r => r!.EvcilHayvan)
                .OrderBy(n => n.Id).ToListAsync()
        };

        return View(model);
    }

    // GET: Admin/Panel/Raporlar  (veriler REST API'den jQuery ile okunur)
    public IActionResult Raporlar() => View();
}
