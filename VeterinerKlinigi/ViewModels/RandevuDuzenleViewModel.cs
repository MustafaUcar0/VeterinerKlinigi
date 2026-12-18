using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

/// <summary>Üyenin bekleyen randevusunu düzenleme formu (hayvan, hizmet ve veteriner değişmez).</summary>
public class RandevuDuzenleViewModel
{
    public int Id { get; set; }

    public string? HayvanAdi { get; set; }
    public int HizmetId { get; set; }
    public string? HizmetAdi { get; set; }
    public int VeterinerId { get; set; }
    public string? VeterinerAdi { get; set; }

    /// <summary>Formda, mevcut randevu saatinin listede de görünmesi için.</summary>
    public string? MevcutTarih { get; set; }
    public string? MevcutSaat { get; set; }

    [Required(ErrorMessage = "Tarih seçiniz.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateTime? Tarih { get; set; }

    [Required(ErrorMessage = "Saat seçiniz.")]
    [Display(Name = "Saat")]
    public string? Saat { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla {1} karakter olabilir.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Şikâyet / Not")]
    public string? UyeNotu { get; set; }
}
