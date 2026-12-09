using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

/// <summary>
/// Tamamlanan bir randevu için veterinerin yazdığı muayene notu.
/// Her randevunun en fazla bir muayene notu olur.
/// </summary>
public class MuayeneNotu
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Randevu")]
    public int RandevuId { get; set; }

    public Randevu? Randevu { get; set; }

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
    [System.ComponentModel.DataAnnotations.Schema.Column(TypeName = "decimal(6,2)")]
    [Display(Name = "Muayenedeki Kilo (kg)")]
    public decimal? OlculenKilo { get; set; }

    [Display(Name = "Yazılma Tarihi")]
    public DateTime OlusturulmaTarihi { get; set; } = DateTime.Now;
}
