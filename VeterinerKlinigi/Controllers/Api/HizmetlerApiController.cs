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

    /// <summary>Aktif hizmetleri listeler. Filtreler: ara, minUcret, maxUcret, maxSure (dk), klinikId.</summary>
    // GET api/hizmetler?ara=aşı&maxUcret=500
    [HttpGet]
    public async Task<ActionResult<List<HizmetDto>>> Listele(string? ara, decimal? minUcret, decimal? maxUcret, int? maxSure, int? klinikId)
    {
        if (minUcret < 0 || maxUcret < 0 || maxSure < 0 || (minUcret > maxUcret))
            return BadRequest(new HataDto("Filtre değerleri geçersiz."));

        var sorgu = _db.Hizmetler.AsNoTracking().Where(h => h.Aktif && h.Klinik!.Aktif);

        if (!string.IsNullOrWhiteSpace(ara))
            sorgu = sorgu.Where(h => h.Ad.Contains(ara));
        if (minUcret != null)
            sorgu = sorgu.Where(h => h.Ucret >= minUcret);
        if (maxUcret != null)
            sorgu = sorgu.Where(h => h.Ucret <= maxUcret);
        if (maxSure != null)
            sorgu = sorgu.Where(h => h.SureDakika <= maxSure);
        if (klinikId != null)
            sorgu = sorgu.Where(h => h.KlinikId == klinikId);

        return await sorgu
            .OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.Ad)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret, h.KlinikId, h.Klinik!.Ad))
            .ToListAsync();
    }

    // GET api/hizmetler/3
    [HttpGet("{id:int}")]
    public async Task<ActionResult<HizmetDto>> Getir(int id)
    {
        var hizmet = await _db.Hizmetler.AsNoTracking()
            .Where(h => h.Id == id && h.Aktif)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret, h.KlinikId, h.Klinik!.Ad))
            .FirstOrDefaultAsync();
        return hizmet is null ? NotFound(new HataDto("Hizmet bulunamadı.")) : hizmet;
    }
}
