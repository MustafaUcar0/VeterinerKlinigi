using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigi.Models;

/// <summary>Klinikte verilen hizmet (muayene, aşı, kısırlaştırma vb.).</summary>
public class Hizmet
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    public Klinik? Klinik { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Hizmet adı {2}-{1} karakter arasında olmalıdır.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Açıklama en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    /// <summary>Hizmetin süresi; randevu çakışma kontrolünde kullanılır.</summary>
    [Required(ErrorMessage = "Süre zorunludur.")]
    [Range(5, 480, ErrorMessage = "Süre {1}-{2} dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Required(ErrorMessage = "Ücret zorunludur.")]
    [Range(typeof(decimal), "0", "100000", ErrorMessage = "Ücret {1}-{2} TL arasında olmalıdır.")]
    [DataType(DataType.Currency)]
    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Aktif mi?")]
    public bool Aktif { get; set; } = true;

    /// <summary>Bu hizmeti verebilen veterinerler (çoka-çok).</summary>
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
