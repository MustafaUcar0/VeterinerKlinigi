using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinigi.Areas.Admin.ViewModels;

/// <summary>Veteriner ekleme/düzenleme formu: kişisel bilgiler + hizmet ve uzmanlık seçimleri.</summary>
public class VeterinerFormViewModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    [Required(ErrorMessage = "Ad alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "Soyad en fazla {1} karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string Soyad { get; set; } = string.Empty;

    [StringLength(30, ErrorMessage = "Unvan en fazla {1} karakter olabilir.")]
    [Display(Name = "Unvan")]
    public string? Unvan { get; set; } = "Vet. Hek.";

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20)]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(100)]
    [Display(Name = "E-posta")]
    public string? Eposta { get; set; }

    [StringLength(1000, ErrorMessage = "Biyografi en fazla {1} karakter olabilir.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Biyografi")]
    public string? Biyografi { get; set; }

    [Display(Name = "Aktif mi?")]
    public bool Aktif { get; set; } = true;

    [Display(Name = "Verdiği Hizmetler")]
    public List<int> SeciliHizmetIdleri { get; set; } = new();

    [Display(Name = "Uzmanlık Alanları")]
    public List<int> SeciliUzmanlikIdleri { get; set; } = new();

    /// <summary>Listede olmayan uzmanlık alanları virgülle ayrılarak yazılır.</summary>
    [StringLength(200, ErrorMessage = "Yeni uzmanlık alanları en fazla {1} karakter olabilir.")]
    [Display(Name = "Yeni Uzmanlık Alanları (virgülle ayırın)")]
    public string? YeniUzmanliklar { get; set; }

    // Formda seçenek olarak gösterilen listeler (post edilmez)
    public List<SelectListItem> Klinikler { get; set; } = new();
    public List<SelectListItem> Hizmetler { get; set; } = new();

    /// <summary>Hizmet Id -> bağlı olduğu klinik Id (formda klinik değişince listeyi süzmek için).</summary>
    public Dictionary<int, int> HizmetKlinikleri { get; set; } = new();
    public List<SelectListItem> UzmanlikAlanlari { get; set; } = new();
}
