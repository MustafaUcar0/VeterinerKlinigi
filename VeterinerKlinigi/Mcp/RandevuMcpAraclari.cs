using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Encodings.Web;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Models.Enums;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Mcp;

/// <summary>
/// Yapay zekâ asistanlarının çağırabileceği MCP araçları. MVC ve REST API ile aynı
/// IRandevuService'i kullanır; sadece giriş yapmış kullanıcının kendi verisini döner.
/// </summary>
[McpServerToolType]
public class RandevuMcpAraclari(IRandevuService randevuServisi, IHttpContextAccessor httpErisimci)
{
  private static readonly JsonSerializerOptions JsonSecenekleri = new()
  {
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    WriteIndented = false
    };

  private string? KullaniciId() =>
    httpErisimci.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

  private static string Json(object veri) => JsonSerializer.Serialize(veri, JsonSecenekleri);

  private static string Hata(string mesaj) => Json(new { basarili = false, hata = mesaj });

  [McpServerTool(Name = "uygun_saatler"), Description("Belirli bir veteriner ve hizmet için verilen günde randevuya uygun başlangıç saatlerini listeler.")]
  public async Task<string> UygunSaatler(
    [Description("Veterinerin numarası")] int veterinerId,
    [Description("Hizmetin numarası")] int hizmetId,
    [Description("Gün, yyyy-MM-dd biçiminde (örnek: 2026-12-20)")] string tarih)
  {
    if (KullaniciId() is null) return Hata("Bu aracı kullanmak için giriş yapılmalıdır.");
    if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
      return Hata("Tarih yyyy-MM-dd biçiminde olmalıdır.");

    var saatler = await randevuServisi.UygunSaatleriGetirAsync(veterinerId, hizmetId, gun);
    return Json(new { basarili = true, saatler = saatler.Select(s => s.ToString("HH:mm")) });
  }

  [McpServerTool(Name = "randevularim"), Description("Giriş yapmış üyenin kendi randevularını listeler. Durum: Bekliyor, Onaylandi, Reddedildi, IptalEdildi, Tamamlandi (boşsa hepsi).")]
  public async Task<string> Randevularim([Description("İsteğe bağlı durum filtresi")] string? durum = null)
  {
    var uyeId = KullaniciId();
    if (uyeId is null) return Hata("Bu aracı kullanmak için giriş yapılmalıdır.");

    RandevuDurumu? filtre = null;
    if (!string.IsNullOrWhiteSpace(durum))
    {
      if (!Enum.TryParse<RandevuDurumu>(durum, true, out var d)) return Hata("Geçersiz durum değeri.");
      filtre = d;
    }

    var randevular = await randevuServisi.UyeRandevulariAsync(uyeId, filtre);
    return Json(new
                {
                  basarili = true,
                  randevular = randevular.Select(r => new
                                                 {
                                                   r.Id,
                                                   r.EvcilHayvanId,
                                                   r.HizmetId,
                                                   r.VeterinerId,
                                                   baslangic = r.BaslangicZamani.ToString("yyyy-MM-dd HH:mm"),
                                                   bitis = r.BitisZamani.ToString("yyyy-MM-dd HH:mm"),
                                                   durum = r.Durum.ToString()
                                                   })
                  });
  }

  [McpServerTool(Name = "asi_takvimi"), Description("Giriş yapmış üyenin hayvanlarının, verilen gün içinde sonraki dozu gelen (ya da geciken) aşılarını listeler.")]
  public async Task<string> AsiTakvimi([Description("Kaç gün ilerisine bakılacağı (1-365, varsayılan 30)")] int gun = 30)
  {
    var uyeId = KullaniciId();
    if (uyeId is null) return Hata("Bu aracı kullanmak için giriş yapılmalıdır.");
    if (gun is < 1 or > 365) return Hata("Gün sayısı 1-365 arasında olmalıdır.");

    var asilar = await randevuServisi.AsiTakvimiAsync(uyeId, gun);
    return Json(new
                {
                  basarili = true,
                  asilar = asilar.Select(a => new
                                         {
                                           a.Id,
                                           hayvan = a.EvcilHayvan?.Ad,
                                           asi = a.AsiAdi,
                                           sonrakiDoz = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd")
                                         })
                  });
  }

  [McpServerTool(Name = "randevu_olustur"), Description("Giriş yapmış üye için, kendi evcil hayvanına 'Bekliyor' durumunda randevu oluşturur. Veri yazan araçtır.")]
  public async Task<string> RandevuOlustur(
    [Description("Evcil hayvanın numarası (üyenin kendi hayvanı olmalı)")] int evcilHayvanId,
    [Description("Hizmetin numarası")] int hizmetId,
    [Description("Veterinerin numarası")] int veterinerId,
    [Description("Başlangıç zamanı, yyyy-MM-dd HH:mm biçiminde")] string baslangic,
    [Description("İsteğe bağlı şikâyet / not")] string? uyeNotu = null)
  {
    var uyeId = KullaniciId();
    if (uyeId is null) return Hata("Bu aracı kullanmak için giriş yapılmalıdır.");
    if (!DateTime.TryParseExact(baslangic, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var zaman))
      return Hata("Başlangıç yyyy-MM-dd HH:mm biçiminde olmalıdır.");

    var sonuc = await randevuServisi.OlusturAsync(uyeId, evcilHayvanId, hizmetId, veterinerId, zaman, uyeNotu);
    return sonuc.Basarili
      ? Json(new { basarili = true, randevuId = sonuc.Randevu!.Id, durum = sonuc.Randevu.Durum.ToString() })
      : Hata(sonuc.Hata ?? "Randevu oluşturulamadı.");
  }

  [McpServerTool(Name = "randevu_iptal"), Description("Giriş yapmış üyenin kendi randevusunu iptal eder. Veri yazan araçtır.")]
  public async Task<string> RandevuIptal([Description("İptal edilecek randevunun numarası")] int randevuId)
  {
    var uyeId = KullaniciId();
    if (uyeId is null) return Hata("Bu aracı kullanmak için giriş yapılmalıdır.");

    var sonuc = await randevuServisi.IptalEtAsync(randevuId, uyeId);
    return sonuc.Basarili
      ? Json(new { basarili = true, randevuId, durum = sonuc.Randevu!.Durum.ToString() })
      : Hata(sonuc.Hata ?? "Randevu iptal edilemedi.");
  }
}
