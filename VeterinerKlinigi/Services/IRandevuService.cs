using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.Enums;

namespace VeterinerKlinigi.Services;

/// <summary>Servis işlemlerinin sonucu: başarılıysa Randevu, değilse hata mesajı döner.</summary>
public record RandevuSonuc(bool Basarili, string? Hata = null, Randevu? Randevu = null)
{
    public static RandevuSonuc Ok(Randevu randevu) => new(true, null, randevu);
    public static RandevuSonuc Hatali(string hata) => new(false, hata);
}

/// <summary>
/// Randevu iş kuralları. MVC controller'ları, REST API ve MCP sunucusu
/// aynı servisi kullanır; böylece kurallar tek yerde tutulur.
/// </summary>
public interface IRandevuService
{
    /// <summary>
    /// Belirtilen veteriner ve hizmet için verilen günde boş başlangıç saatlerini döner
    /// (klinik çalışma saati, veteriner müsaitliği ve mevcut randevular dikkate alınır).
    /// </summary>
    Task<List<DateTime>> UygunSaatleriGetirAsync(int veterinerId, int hizmetId, DateOnly tarih);

    /// <summary>Verilen aralığın uygun olup olmadığını denetler; uygun değilse nedenini döner.</summary>
    Task<string?> UygunsuzlukNedeniAsync(int veterinerId, int hizmetId, DateTime baslangic, int? haricRandevuId = null);

    /// <summary>Üyenin kendi hayvanı için "Bekliyor" durumunda randevu oluşturur.</summary>
    Task<RandevuSonuc> OlusturAsync(string uyeId, int evcilHayvanId, int hizmetId, int veterinerId,
        DateTime baslangic, string? uyeNotu);

    /// <summary>Randevuyu onaylar (Admin ya da ilgili veteriner).</summary>
    Task<RandevuSonuc> OnaylaAsync(int randevuId, string kullaniciId, bool adminMi);

    /// <summary>Randevuyu reddeder (Admin ya da ilgili veteriner).</summary>
    Task<RandevuSonuc> ReddetAsync(int randevuId, string kullaniciId, bool adminMi, string? redNedeni);

    /// <summary>Üye kendi randevusunu iptal eder.</summary>
    Task<RandevuSonuc> IptalEtAsync(int randevuId, string uyeId);

    /// <summary>Onaylı randevuyu tamamlandı olarak işaretler (Admin ya da ilgili veteriner).</summary>
    Task<RandevuSonuc> TamamlaAsync(int randevuId, string kullaniciId, bool adminMi);

    /// <summary>Üyenin yalnızca kendi randevularını listeler.</summary>
    Task<List<Randevu>> UyeRandevulariAsync(string uyeId, RandevuDurumu? durum = null);

    /// <summary>Veterinerin (kullanıcı hesabına bağlı) randevularını listeler.</summary>
    Task<List<Randevu>> VeterinerRandevulariAsync(string kullaniciId, RandevuDurumu? durum = null);

    /// <summary>Tüm randevuları listeler (Admin).</summary>
    Task<List<Randevu>> TumRandevularAsync(RandevuDurumu? durum = null);

    /// <summary>Tamamlanan randevu için muayene notu yazar ya da günceller (Admin ya da ilgili veteriner).</summary>
    Task<RandevuSonuc> MuayeneNotuKaydetAsync(int randevuId, string kullaniciId, bool adminMi,
        string teshis, string? tedavi, string? recete, decimal? olculenKilo);

    /// <summary>Üyenin hayvanlarının, verilen gün içinde sonraki dozu gelen (ya da geciken) aşılarını listeler.</summary>
    Task<List<AsiKaydi>> AsiTakvimiAsync(string uyeId, int gun);

    /// <summary>Randevuyu getirir; sahiplik/yetki kontrolü yapar, yetkisizse null döner.</summary>
    Task<Randevu?> GetirAsync(int randevuId, string kullaniciId, bool adminMi);
}
