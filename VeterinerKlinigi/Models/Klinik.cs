using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

/// <summary>
/// Veteriner kliniği (şube). Uygulama birden fazla klinik tanımlayabilir; her kliniğin kendi
/// çalışma saatleri, hizmetleri ve veteriner kadrosu vardır.
/// </summary>
public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Klinik adı {2}-{1} karakter arasında olmalıdır.")]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(250, ErrorMessage = "Adres en fazla {1} karakter olabilir.")]
    [Display(Name = "Adres")]
    public string? Adres { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20)]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(100)]
    [Display(Name = "E-posta")]
    public string? Eposta { get; set; }

    [StringLength(500, ErrorMessage = "Açıklama en fazla {1} karakter olabilir.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Display(Name = "Aktif mi?")]
    public bool Aktif { get; set; } = true;

    public ICollection<CalismaSaati> CalismaSaatleri { get; set; } = new List<CalismaSaati>();
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
