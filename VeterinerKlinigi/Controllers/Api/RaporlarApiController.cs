using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Api;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

/// <summary>Yönetici raporları (yalnızca Admin). Sorgular servis katmanında LINQ ile yapılır.</summary>
[ApiController]
[Route("api/raporlar")]
[Authorize(AuthenticationSchemes = "Identity.Application,Identity.Bearer", Roles = Roller.Admin)]
public class RaporlarApiController : ControllerBase
{
    private readonly IRandevuService _randevuService;

    public RaporlarApiController(IRandevuService randevuService) => _randevuService = randevuService;

    /// <summary>
    /// Hizmet türüne göre randevu sayısı ve ciro. İptal/ret edilen randevular sayılmaz;
    /// ciro yalnızca tamamlanan randevuların hizmet ücretlerinden hesaplanır.
    /// </summary>
    // GET api/raporlar/hizmet-ciro?baslangic=2026-12-01&bitis=2026-12-31
    [HttpGet("hizmet-ciro")]
    public async Task<ActionResult<HizmetRaporuDto>> HizmetCiro(DateOnly? baslangic, DateOnly? bitis)
    {
        if (baslangic > bitis)
            return BadRequest(new HataDto("Başlangıç tarihi bitişten sonra olamaz."));

        var satirlar = await _randevuService.HizmetRaporuAsync(baslangic, bitis);
        var hizmetler = satirlar
            .Select(s => new HizmetRaporDto(s.HizmetId, s.HizmetAdi, s.ToplamRandevu, s.TamamlananRandevu,
                s.BekleyenRandevu, s.Ciro))
            .ToList();

        return new HizmetRaporuDto(baslangic, bitis, hizmetler.Sum(h => h.ToplamRandevu),
            hizmetler.Sum(h => h.Ciro), hizmetler);
    }
}
