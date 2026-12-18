using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Api;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

/// <summary>Üyenin kendi hayvanlarının aşı takvimi (salt okunur).</summary>
[ApiController]
[Route("api/asi-takvimi")]
[Authorize(AuthenticationSchemes = "Identity.Application,Identity.Bearer", Roles = Roller.Uye)]
public class AsiKayitlariApiController : ControllerBase
{
    private readonly IRandevuService _randevuService;

    public AsiKayitlariApiController(IRandevuService randevuService) => _randevuService = randevuService;

    /// <summary>Sonraki dozu belirtilen gün içinde gelen ya da geciken aşılar.</summary>
    // GET api/asi-takvimi?gun=30
    [HttpGet]
    public async Task<ActionResult<List<AsiDto>>> Listele(int gun = 30)
    {
        if (gun is < 1 or > 365)
            return BadRequest(new HataDto("Gün sayısı 1-365 arasında olmalıdır."));

        var uyeId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var asilar = await _randevuService.AsiTakvimiAsync(uyeId, gun);
        return asilar
            .Select(a => new AsiDto(a.Id, a.EvcilHayvanId, a.EvcilHayvan?.Ad, a.AsiAdi, a.UygulamaTarihi, a.SonrakiDozTarihi))
            .ToList();
    }

    /// <summary>Bir evcil hayvanın aşı geçmişi ve sonraki doz tarihleri (hayvan adıyla; yalnızca kendi hayvanı).</summary>
    // GET api/asi-takvimi/hayvan/Pamuk
    [HttpGet("hayvan/{hayvanAdi}")]
    public async Task<ActionResult<AsiGecmisiDto>> HayvanAsiGecmisi(string hayvanAdi)
    {
        var uyeId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var ozet = await _randevuService.HayvanAsiGecmisiAsync(uyeId, hayvanAdi);
        if (ozet is null)
            return NotFound(new HataDto("Bu adla bir evcil hayvanınız bulunamadı."));

        AsiDto Esle(Models.AsiKaydi a) =>
            new(a.Id, a.EvcilHayvanId, ozet.HayvanAdi, a.AsiAdi, a.UygulamaTarihi, a.SonrakiDozTarihi);

        return new AsiGecmisiDto(ozet.HayvanId, ozet.HayvanAdi,
            ozet.Gecmis.Select(Esle).ToList(), ozet.Yaklasan.Select(Esle).ToList());
    }
}
