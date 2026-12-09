using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

/// <summary>
/// Veterinerin haftalık müsaitlik aralığı (ör. Pazartesi 09:00-12:00).
/// Aynı gün için birden fazla aralık tanımlanabilir.
/// </summary>
public class Musaitlik : IValidatableObject
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }

    public Veteriner? Veteriner { get; set; }

    [Required(ErrorMessage = "Gün seçiniz.")]
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly BaslangicSaati { get; set; }

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly BitisSaati { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BitisSaati <= BaslangicSaati)
        {
            yield return new ValidationResult(
                "Bitiş saati başlangıç saatinden sonra olmalıdır.",
                new[] { nameof(BitisSaati) });
        }
    }
}
