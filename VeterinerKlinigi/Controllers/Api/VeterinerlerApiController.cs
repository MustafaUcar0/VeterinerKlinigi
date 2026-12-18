using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Api;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

/// <summary>Veteriner hekimler ve uygun randevu saatleri (herkese açık, salt okunur).</summary>
[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IRandevuService _randevuService;

    public VeterinerlerApiController(ApplicationDbContext db, IRandevuService randevuService)
    {
        _db = db;
        _randevuService = randevuService;
    }

    /// <summary>Aktif veterinerleri listeler. Filtreler: ara (ad/soyad), hizmetId, uzmanlik, klinikId.</summary>
    // GET api/veterinerler?hizmetId=2&uzmanlik=Cerrahi
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(string? ara, int? hizmetId, string? uzmanlik, int? klinikId)
    {
        var sorgu = _db.Veterinerler.AsNoTracking().Where(v => v.Aktif);

        if (!string.IsNullOrWhiteSpace(ara))
            sorgu = sorgu.Where(v => v.Ad.Contains(ara) || v.Soyad.Contains(ara));
        if (hizmetId != null)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));
        if (!string.IsNullOrWhiteSpace(uzmanlik))
            sorgu = sorgu.Where(v => v.UzmanlikAlanlari.Any(u => u.Ad.Contains(uzmanlik)));
        if (klinikId != null)
            sorgu = sorgu.Where(v => v.KlinikId == klinikId);

        return await sorgu
            .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
            .Select(v => new VeterinerDto(v.Id, v.Ad + " " + v.Soyad, v.Unvan, v.KlinikId, v.Klinik!.Ad,
                v.UzmanlikAlanlari.Select(u => u.Ad).ToList(),
                v.Hizmetler.Select(h => h.Ad).ToList()))
            .ToListAsync();
    }

    /// <summary>Seçilen hizmeti veren veterinerleri ve belirtilen gün için boş saatlerini getirir.</summary>
    // GET api/veterinerler/uygun?hizmetId=1&tarih=2026-12-21
    [HttpGet("uygun")]
    public async Task<ActionResult<List<UygunVeterinerDto>>> Uygun(int hizmetId, DateOnly tarih)
    {
        if (!await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId && h.Aktif))
            return NotFound(new HataDto("Hizmet bulunamadı."));
        if (tarih < DateOnly.FromDateTime(DateTime.Today))
            return BadRequest(new HataDto("Geçmiş bir tarih seçilemez."));

        var liste = await _randevuService.UygunVeterinerleriGetirAsync(hizmetId, tarih);
        return liste.Select(v => new UygunVeterinerDto(v.VeterinerId, v.AdSoyad, v.Unvan, v.Saatler)).ToList();
    }

    // GET api/veterinerler/3
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var veteriner = await _db.Veterinerler.AsNoTracking()
            .Where(v => v.Id == id && v.Aktif)
            .Select(v => new VeterinerDto(v.Id, v.Ad + " " + v.Soyad, v.Unvan, v.KlinikId, v.Klinik!.Ad,
                v.UzmanlikAlanlari.Select(u => u.Ad).ToList(),
                v.Hizmetler.Select(h => h.Ad).ToList()))
            .FirstOrDefaultAsync();
        return veteriner is null ? NotFound(new HataDto("Veteriner bulunamadı.")) : veteriner;
    }

    /// <summary>Veteriner ve hizmet için verilen günde boş randevu saatleri (HH:mm).</summary>
    // GET api/veterinerler/3/uygun-saatler?hizmetId=1&tarih=2026-12-21
    [HttpGet("{id:int}/uygun-saatler")]
    public async Task<ActionResult<List<string>>> UygunSaatler(int id, int hizmetId, DateOnly tarih)
    {
        if (!await _db.Veterinerler.AnyAsync(v => v.Id == id && v.Aktif))
            return NotFound(new HataDto("Veteriner bulunamadı."));
        if (!await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId && h.Aktif))
            return NotFound(new HataDto("Hizmet bulunamadı."));
        if (tarih < DateOnly.FromDateTime(DateTime.Today))
            return BadRequest(new HataDto("Geçmiş bir tarih seçilemez."));

        var saatler = await _randevuService.UygunSaatleriGetirAsync(id, hizmetId, tarih);
        return saatler.Select(s => s.ToString("HH:mm")).ToList();
    }
}
