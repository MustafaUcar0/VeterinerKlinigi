using System.ComponentModel.DataAnnotations;
using VeterinerKlinigi.Models.Enums;

namespace VeterinerKlinigi.Models;

/// <summary>
/// Evcil hayvan + hizmet + veteriner için alınan randevu.
/// Bitiş zamanı, hizmet süresine göre servis katmanında hesaplanır ve
/// veterinerin müsaitliği ile diğer randevularıyla çakışma kontrolü yapılır.
/// </summary>
public class Randevu
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    public Hizmet? Hizmet { get; set; }

    [Required(ErrorMessage = "Veteriner seçiniz.")]
    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }

    public Veteriner? Veteriner { get; set; }

    [Required(ErrorMessage = "Randevu tarihi ve saati zorunludur.")]
    [DataType(DataType.DateTime)]
    [Display(Name = "Başlangıç")]
    public DateTime BaslangicZamani { get; set; }

    /// <summary>BaslangicZamani + Hizmet.SureDakika (servis katmanında atanır).</summary>
    [DataType(DataType.DateTime)]
    [Display(Name = "Bitiş")]
    public DateTime BitisZamani { get; set; }

    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(500, ErrorMessage = "Not en fazla {1} karakter olabilir.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Şikâyet / Not")]
    public string? UyeNotu { get; set; }

    [StringLength(300, ErrorMessage = "Red nedeni en fazla {1} karakter olabilir.")]
    [Display(Name = "Red Nedeni")]
    public string? RedNedeni { get; set; }

    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime OlusturulmaTarihi { get; set; } = DateTime.Now;

    /// <summary>Tamamlanan randevu için yazılan muayene notu (bire-bir).</summary>
    public MuayeneNotu? MuayeneNotu { get; set; }
}
