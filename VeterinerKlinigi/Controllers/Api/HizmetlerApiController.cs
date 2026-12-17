using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Api;
using VeterinerKlinigi.Data;

namespace VeterinerKlinigi.Controllers.Api;

/// <summary>Klinik hizmetleri (herkese açık, salt okunur).</summary>
[ApiController]
[Route("api/hizmetler")]
public class HizmetlerApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public HizmetlerApiController(ApplicationDbContext db) => _db = db;

    /// <summary>Aktif hizmetleri listeler. Filtreler: ara, minUcret, maxUcret, maxSure (dk).</summary>
    // GET api/hizmetler?ara=aşı&maxUcret=500
    [HttpGet]
    public async Task<ActionResult<List<HizmetDto>>> Listele(string? ara, decimal? minUcret, decimal? maxUcret, int? maxSure)
    {
        if (minUcret < 0 || maxUcret < 0 || maxSure < 0 || (minUcret > maxUcret))
            return BadRequest(new HataDto("Filtre değerleri geçersiz."));

        var sorgu = _db.Hizmetler.AsNoTracking().Where(h => h.Aktif);

        if (!string.IsNullOrWhiteSpace(ara))
            sorgu = sorgu.Where(h => h.Ad.Contains(ara));
        if (minUcret != null)
            sorgu = sorgu.Where(h => h.Ucret >= minUcret);
        if (maxUcret != null)
            sorgu = sorgu.Where(h => h.Ucret <= maxUcret);
        if (maxSure != null)
            sorgu = sorgu.Where(h => h.SureDakika <= maxSure);

        return await sorgu
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret))
            .ToListAsync();
    }

    // GET api/hizmetler/3
    [HttpGet("{id:int}")]
    public async Task<ActionResult<HizmetDto>> Getir(int id)
    {
        var hizmet = await _db.Hizmetler.AsNoTracking()
            .Where(h => h.Id == id && h.Aktif)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret))
            .FirstOrDefaultAsync();
        return hizmet is null ? NotFound(new HataDto("Hizmet bulunamadı.")) : hizmet;
    }
}
