using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

/// <summary>
/// Kliniğin haftalık çalışma saatleri. Her gün için tek kayıt tutulur;
/// randevular bu saatlerin dışına taşamaz.
/// </summary>
public class CalismaSaati : IValidatableObject
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    public Klinik? Klinik { get; set; }

    [Required(ErrorMessage = "Gün seçiniz.")]
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Açılış")]
    public TimeOnly AcilisSaati { get; set; } = new(9, 0);

    [DataType(DataType.Time)]
    [Display(Name = "Kapanış")]
    public TimeOnly KapanisSaati { get; set; } = new(18, 0);

    [Display(Name = "Kapalı mı?")]
    public bool Kapali { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Kapali && KapanisSaati <= AcilisSaati)
        {
            yield return new ValidationResult(
                "Kapanış saati açılış saatinden sonra olmalıdır.",
                new[] { nameof(KapanisSaati) });
        }
    }
}
