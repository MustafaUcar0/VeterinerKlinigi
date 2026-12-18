using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.ViewModels;

/// <summary>Admin "Veritabanı" sayfasındaki bir kullanıcı satırı.</summary>
public class VeritabaniKullanici
{
    public string Id { get; set; } = string.Empty;
    public string AdSoyad { get; set; } = string.Empty;
    public string Eposta { get; set; } = string.Empty;
    public DateTime KayitTarihi { get; set; }
    public List<string?> Roller { get; set; } = new();
    public int HayvanSayisi { get; set; }
}

/// <summary>Admin "Veritabanı" sayfası: kullanıcılar ve tabloların özeti (salt okunur).</summary>
public class VeritabaniViewModel
{
    public List<VeritabaniKullanici> Kullanicilar { get; set; } = new();
    public List<KeyValuePair<string, int>> TabloSayilari { get; set; } = new();
    public List<EvcilHayvan> Hayvanlar { get; set; } = new();
    public List<AsiKaydi> Asilar { get; set; } = new();
    public List<Randevu> Randevular { get; set; } = new();
    public List<MuayeneNotu> Notlar { get; set; } = new();
}
