using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Api;

// REST API'nin döndürdüğü / aldığı veri sınıfları (entity'ler doğrudan dışarı verilmez)

public record KlinikDto(int Id, string Ad, string? Adres, string? Telefon, string? Eposta, string? Aciklama);

public record CalismaSaatiDto(string Gun, string? Acilis, string? Kapanis, bool Kapali);

public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret, int KlinikId, string? KlinikAdi);

public record VeterinerDto(int Id, string AdSoyad, string? Unvan, int KlinikId, string? KlinikAdi, List<string> UzmanlikAlanlari, List<string> Hizmetler);

public record RandevuDto(int Id, int EvcilHayvanId, string? EvcilHayvanAdi, int HizmetId, string? HizmetAdi,
    int VeterinerId, string? VeterinerAdi, DateTime Baslangic, DateTime Bitis, string Durum,
    string? UyeNotu, string? RedNedeni);

public record AsiDto(int Id, int EvcilHayvanId, string? EvcilHayvanAdi, string AsiAdi,
    DateOnly UygulamaTarihi, DateOnly? SonrakiDozTarihi);

public record UygunVeterinerDto(int VeterinerId, string AdSoyad, string? Unvan, List<string> UygunSaatler);

public record HizmetRaporDto(int HizmetId, string HizmetAdi, int ToplamRandevu, int TamamlananRandevu,
    int BekleyenRandevu, decimal Ciro);

public record HizmetRaporuDto(DateOnly? Baslangic, DateOnly? Bitis, int ToplamRandevu, decimal ToplamCiro,
    List<HizmetRaporDto> Hizmetler);

public record AsiGecmisiDto(int EvcilHayvanId, string EvcilHayvanAdi, List<AsiDto> Gecmis, List<AsiDto> Yaklasan);

public record MuayeneNotuDto(string Teshis, string? Tedavi, string? Recete, decimal? OlculenKilo);

/// <summary>POST /api/randevular gövdesi.</summary>
public class RandevuOlusturIstegi
{
    [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçiniz.")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçiniz.")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçiniz.")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Başlangıç zamanı zorunludur.")]
    public DateTime? Baslangic { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla {1} karakter olabilir.")]
    public string? UyeNotu { get; set; }
}

/// <summary>PUT /api/randevular/{id} gövdesi (bekleyen randevunun zamanını değiştirir).</summary>
public class RandevuGuncelleIstegi
{
    [Required(ErrorMessage = "Başlangıç zamanı zorunludur.")]
    public DateTime? Baslangic { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla {1} karakter olabilir.")]
    public string? UyeNotu { get; set; }
}

/// <summary>PUT /api/randevular/{id}/muayene-notu gövdesi.</summary>
public class MuayeneNotuIstegi
{
    [Required(ErrorMessage = "Teşhis zorunludur.")]
    [StringLength(1000)]
    public string Teshis { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Tedavi { get; set; }

    [StringLength(500)]
    public string? Recete { get; set; }

    [Range(typeof(decimal), "0.01", "1000", ErrorMessage = "Kilo 0.01-1000 kg arasında olmalıdır.")]
    public decimal? OlculenKilo { get; set; }
}

/// <summary>Hata yanıtı gövdesi.</summary>
public record HataDto(string Hata);
