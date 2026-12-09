using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Models;

/// <summary>
/// Sistemin kullanıcısı (Identity). Üyeler (hayvan sahipleri), veterinerler ve
/// admin bu sınıfla temsil edilir; rol ayrımı Identity rolleriyle yapılır.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Required(ErrorMessage = "Ad alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "Soyad en fazla {1} karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string Soyad { get; set; } = string.Empty;

    [Display(Name = "Kayıt Tarihi")]
    public DateTime KayitTarihi { get; set; } = DateTime.Now;

    [NotMapped]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad => $"{Ad} {Soyad}";

    /// <summary>Üyenin sahip olduğu evcil hayvanlar.</summary>
    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();

    /// <summary>Kullanıcı bir veterinerse bağlı olduğu veteriner kaydı (yoksa null).</summary>
    public Veteriner? Veteriner { get; set; }
}
