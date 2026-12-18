using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Api;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.Enums;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

/// <summary>
/// Randevu REST API'si. Çerez ya da Bearer token ile çağrılır; MVC ve MCP ile aynı
/// IRandevuService'i kullanır. Kullanıcı yalnızca yetkisi olduğu randevuları görür.
/// </summary>
[ApiController]
[Route("api/randevular")]
[Authorize(AuthenticationSchemes = "Identity.Application,Identity.Bearer")]
public class RandevularApiController : ControllerBase
{
    private readonly IRandevuService _randevuService;

    public RandevularApiController(IRandevuService randevuService) => _randevuService = randevuService;

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool AdminMi => User.IsInRole(Roller.Admin);

    internal static RandevuDto Esle(Randevu r) => new(r.Id, r.EvcilHayvanId, r.EvcilHayvan?.Ad, r.HizmetId, r.Hizmet?.Ad,
        r.VeterinerId, r.Veteriner?.AdSoyad, r.BaslangicZamani, r.BitisZamani, r.Durum.ToString(),
        r.UyeNotu, r.RedNedeni);

    /// <summary>İş kuralı hatasını uygun HTTP koduna çevirir (404, 403 ya da 409).</summary>
    private ActionResult HataDon(RandevuSonuc sonuc)
    {
        var hata = sonuc.Hata ?? "İşlem gerçekleştirilemedi.";
        if (hata.Contains("bulunamadı")) return NotFound(new HataDto(hata));
        if (hata.Contains("yetkiniz yok")) return StatusCode(StatusCodes.Status403Forbidden, new HataDto(hata));
        return Conflict(new HataDto(hata));
    }

    /// <summary>Kullanıcının görebildiği randevular (üye: kendisi, veteriner: kendisi, admin: hepsi).</summary>
    // GET api/randevular?durum=Bekliyor&baslangic=2026-12-20&bitis=2026-12-31
    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> Listele(RandevuDurumu? durum, DateTime? baslangic, DateTime? bitis)
    {
        if (baslangic > bitis)
            return BadRequest(new HataDto("Başlangıç tarihi bitişten sonra olamaz."));

        var liste = AdminMi ? await _randevuService.TumRandevularAsync(durum)
            : User.IsInRole(Roller.Veteriner) ? await _randevuService.VeterinerRandevulariAsync(KullaniciId, durum)
            : await _randevuService.UyeRandevulariAsync(KullaniciId, durum);

        return liste
            .Where(r => baslangic == null || r.BaslangicZamani >= baslangic)
            .Where(r => bitis == null || r.BaslangicZamani <= bitis)
            .Select(Esle)
            .ToList();
    }

    // GET api/randevular/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        // Yetkisiz kullanıcı için de 404 döner; randevunun varlığı sızdırılmaz
        var randevu = await _randevuService.GetirAsync(id, KullaniciId, AdminMi);
        return randevu is null ? NotFound(new HataDto("Randevu bulunamadı.")) : Esle(randevu);
    }

    /// <summary>Üye kendi hayvanı için "Bekliyor" durumunda randevu oluşturur.</summary>
    // POST api/randevular
    [HttpPost]
    [Authorize(Roles = Roller.Uye)]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturIstegi istek)
    {
        var sonuc = await _randevuService.OlusturAsync(KullaniciId, istek.EvcilHayvanId, istek.HizmetId,
            istek.VeterinerId, istek.Baslangic!.Value, istek.UyeNotu);
        if (!sonuc.Basarili)
            return BadRequest(new HataDto(sonuc.Hata ?? "Randevu oluşturulamadı."));

        var randevu = await _randevuService.GetirAsync(sonuc.Randevu!.Id, KullaniciId, false);
        return CreatedAtAction(nameof(Getir), new { id = sonuc.Randevu.Id }, Esle(randevu!));
    }

    /// <summary>Üye, bekleyen randevusunun zamanını/notunu değiştirir.</summary>
    // PUT api/randevular/5
    [HttpPut("{id:int}")]
    [Authorize(Roles = Roller.Uye)]
    public async Task<ActionResult> Guncelle(int id, RandevuGuncelleIstegi istek)
    {
        var sonuc = await _randevuService.GuncelleAsync(id, KullaniciId, istek.Baslangic!.Value, istek.UyeNotu);
        return sonuc.Basarili ? NoContent() : HataDon(sonuc);
    }

    /// <summary>Randevuyu siler (Admin: hepsi; üye: kendi reddedilmiş/iptal edilmiş randevusu).</summary>
    // DELETE api/randevular/5
    [HttpDelete("{id:int}")]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Uye}")]
    public async Task<ActionResult> Sil(int id)
    {
        var sonuc = await _randevuService.SilAsync(id, KullaniciId, AdminMi);
        return sonuc.Basarili ? NoContent() : HataDon(sonuc);
    }

    // POST api/randevular/5/iptal
    [HttpPost("{id:int}/iptal")]
    [Authorize(Roles = Roller.Uye)]
    public async Task<ActionResult> Iptal(int id)
    {
        var sonuc = await _randevuService.IptalEtAsync(id, KullaniciId);
        return sonuc.Basarili ? NoContent() : HataDon(sonuc);
    }

    // POST api/randevular/5/onayla
    [HttpPost("{id:int}/onayla")]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
    public async Task<ActionResult> Onayla(int id)
    {
        var sonuc = await _randevuService.OnaylaAsync(id, KullaniciId, AdminMi);
        return sonuc.Basarili ? NoContent() : HataDon(sonuc);
    }

    // POST api/randevular/5/reddet?redNedeni=...
    [HttpPost("{id:int}/reddet")]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
    public async Task<ActionResult> Reddet(int id, string? redNedeni)
    {
        var sonuc = await _randevuService.ReddetAsync(id, KullaniciId, AdminMi, redNedeni);
        return sonuc.Basarili ? NoContent() : HataDon(sonuc);
    }

    // POST api/randevular/5/tamamla
    [HttpPost("{id:int}/tamamla")]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
    public async Task<ActionResult> Tamamla(int id)
    {
        var sonuc = await _randevuService.TamamlaAsync(id, KullaniciId, AdminMi);
        return sonuc.Basarili ? NoContent() : HataDon(sonuc);
    }

    // PUT api/randevular/5/muayene-notu
    [HttpPut("{id:int}/muayene-notu")]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
    public async Task<ActionResult> MuayeneNotu(int id, MuayeneNotuIstegi istek)
    {
        var sonuc = await _randevuService.MuayeneNotuKaydetAsync(id, KullaniciId, AdminMi,
            istek.Teshis, istek.Tedavi, istek.Recete, istek.OlculenKilo);
        if (sonuc.Basarili) return NoContent();
        // Tamamlanmamış randevuya not yazılması bir durum çakışmasıdır (409)
        return HataDon(sonuc);
    }
}
