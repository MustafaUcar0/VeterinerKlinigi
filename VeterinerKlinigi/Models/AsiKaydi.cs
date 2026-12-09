using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

/// <summary>Evcil hayvana uygulanan aşı kaydı.</summary>
public class AsiKaydi : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Aşı adı {2}-{1} karakter arasında olmalıdır.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Uygulama Tarihi")]
    public DateOnly UygulamaTarihi { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    [StringLength(500, ErrorMessage = "Notlar en fazla {1} karakter olabilir.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Notlar")]
    public string? Notlar { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (UygulamaTarihi > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Uygulama tarihi bugünden ileri bir tarih olamaz.",
                new[] { nameof(UygulamaTarihi) });
        }

        if (SonrakiDozTarihi.HasValue && SonrakiDozTarihi.Value <= UygulamaTarihi)
        {
            yield return new ValidationResult(
                "Sonraki doz tarihi uygulama tarihinden sonra olmalıdır.",
                new[] { nameof(SonrakiDozTarihi) });
        }
    }
}
