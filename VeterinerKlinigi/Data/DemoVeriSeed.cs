using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

/// <summary>
/// Uygulamanın boş görünmemesi için örnek klinik, hizmet, uzmanlık alanı, veteriner ve müsaitlik
/// kayıtları ekler. Yalnızca hiç hizmet tanımlı değilse çalışır; Admin panelinden bu kayıtlar
/// değiştirilebilir ya da silinebilir.
/// </summary>
public static class DemoVeriSeed
{
    public static async Task BaslatAsync(ApplicationDbContext db)
    {
        if (await db.Hizmetler.AnyAsync()) return;

        // Birinci klinik (Id = 1) model tohum verisiyle (HasData) gelir; ikinci klinik burada eklenir.
        var merkez = await db.Klinikler.FirstAsync(k => k.Id == 1);
        var sube = new Klinik
        {
            Ad = "Sapanca Şube Kliniği",
            Adres = "Kırkpınar Mah. Göl Cad. No: 12, Sapanca / Sakarya",
            Telefon = "0264 111 11 11",
            Eposta = "sapanca@veterinerklinigi.example",
            Aciklama = "Küçük hayvan ve egzotik hayvan muayenesi ile bakım hizmetleri."
        };
        db.Klinikler.Add(sube);
        await db.SaveChangesAsync();

        // Uzmanlık alanları
        var uzmanliklar = new Dictionary<string, UzmanlikAlani>();
        foreach (var (ad, aciklama) in new[]
        {
            ("Küçük Hayvan", "Kedi ve köpek sağlığı"),
            ("Egzotik Hayvan", "Kuş, kemirgen ve sürüngenler"),
            ("Cerrahi", "Ameliyat ve cerrahi müdahaleler"),
            ("Dermatoloji", "Deri ve tüy hastalıkları"),
            ("Dahiliye", "İç hastalıkları")
        })
        {
            var kayit = await db.UzmanlikAlanlari.FirstOrDefaultAsync(u => u.Ad == ad)
                        ?? db.UzmanlikAlanlari.Add(new UzmanlikAlani { Ad = ad, Aciklama = aciklama }).Entity;
            uzmanliklar[ad] = kayit;
        }

        // Hizmetler (klinik başına ad benzersizdir)
        Hizmet H(Klinik k, string ad, string aciklama, int sure, decimal ucret) =>
            new() { Klinik = k, Ad = ad, Aciklama = aciklama, SureDakika = sure, Ucret = ucret };

        var merkezHizmetleri = new[]
        {
            H(merkez, "Genel Muayene", "Genel sağlık kontrolü ve muayene.", 30, 350m),
            H(merkez, "Aşı Uygulaması", "Karma, kuduz ve diğer rutin aşılar.", 15, 250m),
            H(merkez, "Kan Tahlili", "Kan örneği alınması ve değerlendirilmesi.", 20, 450m),
            H(merkez, "Diş Temizliği", "Diş taşı temizliği ve ağız muayenesi.", 45, 800m),
            H(merkez, "Kısırlaştırma", "Cerrahi kısırlaştırma operasyonu.", 90, 2500m),
            H(merkez, "Tıraş ve Bakım", "Tüy kesimi, tırnak bakımı ve banyo.", 60, 600m)
        };
        var subeHizmetleri = new[]
        {
            H(sube, "Genel Muayene", "Kedi, köpek ve egzotik hayvanlar için muayene.", 30, 400m),
            H(sube, "Aşı Uygulaması", "Rutin aşılar.", 15, 275m),
            H(sube, "Tıraş ve Bakım", "Tüy kesimi ve bakım.", 45, 550m),
            H(sube, "Dermatolojik Muayene", "Deri ve tüy sorunları için muayene.", 30, 500m)
        };
        db.Hizmetler.AddRange(merkezHizmetleri);
        db.Hizmetler.AddRange(subeHizmetleri);

        Veteriner V(Klinik k, string unvan, string ad, string soyad, string bio, string[] uzm, Hizmet[] hizmetler)
        {
            var v = new Veteriner { Klinik = k, Unvan = unvan, Ad = ad, Soyad = soyad, Biyografi = bio };
            foreach (var u in uzm) v.UzmanlikAlanlari.Add(uzmanliklar[u]);
            foreach (var h in hizmetler) v.Hizmetler.Add(h);
            return v;
        }

        Hizmet[] Sec(Hizmet[] liste, params string[] adlar) => liste.Where(h => adlar.Contains(h.Ad)).ToArray();

        var veterinerler = new[]
        {
            V(merkez, "Vet. Hek.", "Ayşe", "Yılmaz", "Kedi ve köpek dahiliyesi üzerine çalışır.",
              new[] { "Küçük Hayvan", "Dahiliye" }, Sec(merkezHizmetleri, "Genel Muayene", "Aşı Uygulaması", "Kan Tahlili")),
            V(merkez, "Op. Dr.", "Mehmet", "Demir", "Cerrahi operasyonlar ve diş sağlığı.",
              new[] { "Cerrahi", "Küçük Hayvan" }, Sec(merkezHizmetleri, "Genel Muayene", "Diş Temizliği", "Kısırlaştırma")),
            V(merkez, "Vet. Hek.", "Zeynep", "Arslan", "Tüy, tırnak ve deri bakımı.",
              new[] { "Dermatoloji" }, Sec(merkezHizmetleri, "Tıraş ve Bakım", "Aşı Uygulaması")),
            V(sube, "Vet. Hek.", "Elif", "Kaya", "Kuş, kemirgen ve sürüngen muayenesi.",
              new[] { "Egzotik Hayvan", "Küçük Hayvan" }, Sec(subeHizmetleri, "Genel Muayene", "Aşı Uygulaması")),
            V(sube, "Dr. Vet. Hek.", "Can", "Öztürk", "Deri hastalıkları ve bakım.",
              new[] { "Dermatoloji" }, Sec(subeHizmetleri, "Dermatolojik Muayene", "Tıraş ve Bakım", "Genel Muayene"))
        };

        foreach (var vet in veterinerler)
        {
            // Hafta içi 09:00-12:00 ve 13:00-17:00, Cumartesi 10:00-14:00
            foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            {
                vet.Musaitlikler.Add(new Musaitlik { Gun = gun, BaslangicSaati = new TimeOnly(9, 0), BitisSaati = new TimeOnly(12, 0) });
                vet.Musaitlikler.Add(new Musaitlik { Gun = gun, BaslangicSaati = new TimeOnly(13, 0), BitisSaati = new TimeOnly(17, 0) });
            }
            vet.Musaitlikler.Add(new Musaitlik { Gun = DayOfWeek.Saturday, BaslangicSaati = new TimeOnly(10, 0), BitisSaati = new TimeOnly(14, 0) });
        }

        db.Veterinerler.AddRange(veterinerler);
        await db.SaveChangesAsync();
    }
}
