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
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    WriteIndented = false
    };

  private string? KullaniciId() =>
    httpErisimci.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

  private static string Json(object veri) => JsonSerializer.Serialize(veri, JsonSecenekleri);

  private static string Hata(string mesaj) => Json(new { basarili = false, hata = mesaj });

  [McpServerTool(Name = "hizmetler"), Description("Kliniklerde verilen hizmetleri (numara, klinik, ad, süre, ücret) listeler. Diğer araçlar için hizmet numarasını buradan öğrenin.")]
  public async Task<string> Hizmetler()
  {
    if (KullaniciId() is null) return Hata("Bu aracı kullanmak için giriş yapılmalıdır.");
    var hizmetler = await randevuServisi.HizmetleriListeleAsync();
    return Json(new
                {
                  basarili = true,
                  hizmetler = hizmetler.Select(h => new { h.Id, h.Ad, klinikId = h.KlinikId, klinik = h.Klinik?.Ad, sureDakika = h.SureDakika, ucret = h.Ucret })
                });
  }

  [McpServerTool(Name = "hayvanlarim"), Description("Giriş yapmış üyenin kendi evcil hayvanlarını (numara, ad, tür, ırk) listeler.")]
  public async Task<string> Hayvanlarim()
  {
    var uyeId = KullaniciId();
    if (uyeId is null) return Hata("Bu aracı kullanmak için giriş yapılmalıdır.");
    var hayvanlar = await randevuServisi.UyeHayvanlariAsync(uyeId);
    return Json(new
                {
                  basarili = true,
                  hayvanlar = hayvanlar.Select(h => new { h.Id, h.Ad, tur = h.Tur.ToString(), h.Irk })
                });
  }

  [McpServerTool(Name = "uygun_saatler"), Description("Verilen gün için seçilen hizmeti veren veterinerleri ve her birinin boş randevu saatlerini listeler. veterinerId verilirse yalnızca o veteriner listelenir.")]
  public async Task<string> UygunSaatler(
    [Description("Hizmetin numarası (hizmetler aracıyla öğrenilir)")] int hizmetId,
    [Description("Gün, yyyy-MM-dd biçiminde (örnek: 2026-12-20)")] string tarih,
    [Description("İsteğe bağlı veteriner numarası")] int? veterinerId = null)
  {
    if (KullaniciId() is null) return Hata("Bu aracı kullanmak için giriş yapılmalıdır.");
    if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
      return Hata("Tarih yyyy-MM-dd biçiminde olmalıdır.");
    if (gun < DateOnly.FromDateTime(DateTime.Today)) return Hata("Geçmiş bir tarih seçilemez.");

    var veterinerler = await randevuServisi.UygunVeterinerleriGetirAsync(hizmetId, gun);
    if (veterinerId is not null)
      veterinerler = veterinerler.Where(v => v.VeterinerId == veterinerId).ToList();
    if (veterinerler.Count == 0) return Hata("Bu hizmeti veren veteriner bulunamadı.");

    return Json(new
                {
                  basarili = true,
                  tarih = tarih,
                  veterinerler = veterinerler.Select(v => new
                                                     {
                                                       v.VeterinerId,
                                                       ad = ((v.Unvan ?? "") + " " + v.AdSoyad).Trim(),
                                                       saatler = v.Saatler
                                                     })
                });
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

  [McpServerTool(Name = "asi_takvimi"), Description("Adı verilen evcil hayvanın (yalnızca kullanıcının kendi hayvanı) geçmiş aşılarını ve sonraki doz tarihlerini döner. Örnek: 'Pamuk'un bir sonraki aşısı ne zaman?'")]
  public async Task<string> AsiTakvimi([Description("Evcil hayvanın adı (örnek: Pamuk)")] string hayvanAdi)
  {
    var uyeId = KullaniciId();
    if (uyeId is null) return Hata("Bu aracı kullanmak için giriş yapılmalıdır.");
    if (string.IsNullOrWhiteSpace(hayvanAdi)) return Hata("Hayvan adı boş olamaz.");

    var ozet = await randevuServisi.HayvanAsiGecmisiAsync(uyeId, hayvanAdi);
    if (ozet is null) return Hata($"'{hayvanAdi}' adında bir evcil hayvanınız bulunamadı.");

    var bugun = DateOnly.FromDateTime(DateTime.Today);
    // Liste tarihe göre sıralıdır; ilk kayıt en yakın (ya da gecikmiş) doz olur
    var siradaki = ozet.Yaklasan.FirstOrDefault();
    return Json(new
                {
                  basarili = true,
                  hayvan = ozet.HayvanAdi,
                  sonrakiAsi = siradaki is null ? null : new
                  {
                    asi = siradaki.AsiAdi,
                    tarih = siradaki.SonrakiDozTarihi?.ToString("yyyy-MM-dd"),
                    gecikmis = siradaki.SonrakiDozTarihi < bugun
                  },
                  gecmis = ozet.Gecmis.Select(a => new { asi = a.AsiAdi, tarih = a.UygulamaTarihi.ToString("yyyy-MM-dd") }),
                  yaklasan = ozet.Yaklasan.Select(a => new { asi = a.AsiAdi, sonrakiDoz = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd") })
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
