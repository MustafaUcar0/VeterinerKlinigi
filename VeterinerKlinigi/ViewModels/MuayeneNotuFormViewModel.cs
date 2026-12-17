using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

/// <summary>Veterinerin tamamlanan randevu için yazdığı muayene notu formu.</summary>
public class MuayeneNotuFormViewModel
{
    public int RandevuId { get; set; }

    [Required(ErrorMessage = "Teşhis/bulgular alanı zorunludur.")]
    [StringLength(1000, ErrorMessage = "Teşhis en fazla {1} karakter olabilir.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Teşhis / Bulgular")]
    public string Teshis { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Tedavi en fazla {1} karakter olabilir.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Uygulanan Tedavi")]
    public string? Tedavi { get; set; }

    [StringLength(500, ErrorMessage = "Reçete en fazla {1} karakter olabilir.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Reçete")]
    public string? Recete { get; set; }

    [Range(typeof(decimal), "0.01", "1000", ErrorMessage = "Kilo {1}-{2} kg arasında olmalıdır.")]
    [Display(Name = "Muayenedeki Kilo (kg)")]
    public decimal? OlculenKilo { get; set; }
}
