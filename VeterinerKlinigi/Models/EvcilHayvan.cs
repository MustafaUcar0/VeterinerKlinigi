using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using VeterinerKlinigi.Models.Enums;

namespace VeterinerKlinigi.Models;

/// <summary>Bir üyeye (hayvan sahibine) ait evcil hayvan.</summary>
public class EvcilHayvan : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla {1} karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür seçiniz.")]
    [Display(Name = "Tür")]
    public HayvanTuru Tur { get; set; }

    [StringLength(50, ErrorMessage = "Irk en fazla {1} karakter olabilir.")]
    [Display(Name = "Irk")]
    public string? Irk { get; set; }

    [Display(Name = "Cinsiyet")]
    public Cinsiyet Cinsiyet { get; set; } = Cinsiyet.Bilinmiyor;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly DogumTarihi { get; set; }

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(typeof(decimal), "0.01", "1000", ErrorMessage = "Kilo {1}-{2} kg arasında olmalıdır.")]
    [Column(TypeName = "decimal(6,2)")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    [StringLength(500, ErrorMessage = "Notlar en fazla {1} karakter olabilir.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Notlar")]
    public string? Notlar { get; set; }

    /// <summary>
    /// Sahibin kullanıcı Id'si. Formdan alınmaz; controller'da giriş yapan
    /// kullanıcıdan atanır (başkası adına kayıt/erişim engellenir).
    /// </summary>
    [Display(Name = "Sahibi")]
    public string SahipId { get; set; } = string.Empty;

    public ApplicationUser? Sahip { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();

    /// <summary>Bugüne göre yaş (yıl).</summary>
    [NotMapped]
    [Display(Name = "Yaş")]
    public int Yas
    {
        get
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);
            var yas = bugun.Year - DogumTarihi.Year;
            if (DogumTarihi > bugun.AddYears(-yas)) yas--;
            return Math.Max(yas, 0);
        }
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (DogumTarihi > bugun)
        {
            yield return new ValidationResult(
                "Doğum tarihi bugünden ileri bir tarih olamaz.",
                new[] { nameof(DogumTarihi) });
        }
        else if (DogumTarihi < bugun.AddYears(-100))
        {
            yield return new ValidationResult(
                "Doğum tarihi geçerli değil.",
                new[] { nameof(DogumTarihi) });
        }
    }
}
