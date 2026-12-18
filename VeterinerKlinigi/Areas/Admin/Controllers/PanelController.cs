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

    // GET: Admin/Panel/Raporlar  (veriler REST API'den jQuery ile okunur)
    public IActionResult Raporlar() => View();
}
