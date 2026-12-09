using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models.Enums;

/// <summary>
/// Randevunun yaşam döngüsündeki durumu. Randevu "Bekliyor" olarak oluşur;
/// Admin ya da ilgili veteriner onaylar veya reddeder.
/// </summary>
public enum RandevuDurumu
{
    [Display(Name = "Bekliyor")]
    Bekliyor = 0,

    [Display(Name = "Onaylandı")]
    Onaylandi = 1,

    [Display(Name = "Reddedildi")]
    Reddedildi = 2,

    [Display(Name = "Tamamlandı")]
    Tamamlandi = 3,

    [Display(Name = "İptal Edildi")]
    IptalEdildi = 4
}

/// <summary>Klinikte kabul edilen evcil hayvan türleri.</summary>
public enum HayvanTuru
{
    [Display(Name = "Kedi")]
    Kedi = 0,

    [Display(Name = "Köpek")]
    Kopek = 1,

    [Display(Name = "Kuş")]
    Kus = 2,

    [Display(Name = "Tavşan")]
    Tavsan = 3,

    [Display(Name = "Kemirgen")]
    Kemirgen = 4,

    [Display(Name = "Sürüngen")]
    Surungen = 5,

    [Display(Name = "Diğer")]
    Diger = 6
}

/// <summary>Evcil hayvanın cinsiyeti.</summary>
public enum Cinsiyet
{
    [Display(Name = "Bilinmiyor")]
    Bilinmiyor = 0,

    [Display(Name = "Dişi")]
    Disi = 1,

    [Display(Name = "Erkek")]
    Erkek = 2
}
