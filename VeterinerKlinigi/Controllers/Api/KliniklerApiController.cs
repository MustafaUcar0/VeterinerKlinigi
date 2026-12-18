using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Api;
using VeterinerKlinigi.Data;

namespace VeterinerKlinigi.Controllers.Api;

/// <summary>Klinikler ve çalışma saatleri (herkese açık, salt okunur).</summary>
[ApiController]
[Route("api/klinikler")]
public class KliniklerApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public KliniklerApiController(ApplicationDbContext db) => _db = db;

    /// <summary>Aktif klinikleri listeler. Filtre: ara (klinik adı).</summary>
    // GET api/klinikler?ara=sapanca
    [HttpGet]
    public async Task<ActionResult<List<KlinikDto>>> Listele(string? ara)
    {
        var sorgu = _db.Klinikler.AsNoTracking().Where(k => k.Aktif);
        if (!string.IsNullOrWhiteSpace(ara))
            sorgu = sorgu.Where(k => k.Ad.Contains(ara));

        return await sorgu
            .OrderBy(k => k.Ad)
            .Select(k => new KlinikDto(k.Id, k.Ad, k.Adres, k.Telefon, k.Eposta, k.Aciklama))
            .ToListAsync();
    }

    // GET api/klinikler/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<KlinikDto>> Getir(int id)
    {
        var klinik = await _db.Klinikler.AsNoTracking()
            .Where(k => k.Id == id && k.Aktif)
            .Select(k => new KlinikDto(k.Id, k.Ad, k.Adres, k.Telefon, k.Eposta, k.Aciklama))
            .FirstOrDefaultAsync();
        return klinik is null ? NotFound(new HataDto("Klinik bulunamadı.")) : klinik;
    }

    /// <summary>Kliniğin haftalık çalışma saatleri (Pazartesi'den Pazar'a).</summary>
    // GET api/klinikler/1/calisma-saatleri
    [HttpGet("{id:int}/calisma-saatleri")]
    public async Task<ActionResult<List<CalismaSaatiDto>>> CalismaSaatleri(int id)
    {
        if (!await _db.Klinikler.AnyAsync(k => k.Id == id && k.Aktif))
            return NotFound(new HataDto("Klinik bulunamadı."));

        var saatler = await _db.CalismaSaatleri.AsNoTracking()
            .Where(c => c.KlinikId == id)
            .ToListAsync();

        return saatler
            .OrderBy(c => c.Gun == DayOfWeek.Sunday ? 7 : (int)c.Gun)
            .Select(c => new CalismaSaatiDto(c.Gun.ToString(),
                c.Kapali ? null : c.AcilisSaati.ToString("HH:mm"),
                c.Kapali ? null : c.KapanisSaati.ToString("HH:mm"),
                c.Kapali))
            .ToList();
    }
}
