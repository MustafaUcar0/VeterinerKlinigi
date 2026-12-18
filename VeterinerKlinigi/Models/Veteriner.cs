using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigi.Models;

/// <summary>Klinikte çalışan veteriner hekim.</summary>
public class Veteriner
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    public Klinik? Klinik { get; set; }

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

    /// <summary>
    /// Veterinerin sisteme giriş yaptığı Identity hesabı (Veteriner rolünde).
    /// Hesap henüz açılmadıysa null olabilir.
    /// </summary>
    [Display(Name = "Kullanıcı Hesabı")]
    public string? KullaniciId { get; set; }

    public ApplicationUser? Kullanici { get; set; }

    [NotMapped]
    [Display(Name = "Veteriner")]
    public string AdSoyad => $"{Unvan} {Ad} {Soyad}".Trim();

    public ICollection<UzmanlikAlani> UzmanlikAlanlari { get; set; } = new List<UzmanlikAlani>();

    /// <summary>Veterinerin verebildiği hizmetler (çoka-çok).</summary>
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

    /// <summary>Haftalık müsaitlik saatleri.</summary>
    public ICollection<Musaitlik> Musaitlikler { get; set; } = new List<Musaitlik>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
