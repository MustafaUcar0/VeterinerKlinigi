using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

/// <summary>
/// Randevu alma ekranının boş kalmaması için örnek hizmet, uzmanlık alanı, veteriner ve
/// müsaitlik kayıtları ekler. Yalnızca ilgili tablolar boşsa çalışır; Admin panelinden
/// bu kayıtlar değiştirilebilir ya da silinebilir.
/// </summary>
public static class DemoVeriSeed
{
    public static async Task BaslatAsync(ApplicationDbContext db)
    {
        if (!await db.Hizmetler.AnyAsync())
        {
            db.Hizmetler.AddRange(
                new Hizmet { Ad = "Genel Muayene", Aciklama = "Genel sağlık kontrolü ve muayene.", SureDakika = 30, Ucret = 350m },
                new Hizmet { Ad = "Aşı Uygulaması", Aciklama = "Karma, kuduz ve diğer rutin aşılar.", SureDakika = 15, Ucret = 250m },
                new Hizmet { Ad = "Kan Tahlili", Aciklama = "Kan örneği alınması ve değerlendirilmesi.", SureDakika = 20, Ucret = 450m },
                new Hizmet { Ad = "Diş Bakımı", Aciklama = "Diş taşı temizliği ve ağız muayenesi.", SureDakika = 45, Ucret = 800m },
                new Hizmet { Ad = "Kısırlaştırma", Aciklama = "Cerrahi kısırlaştırma operasyonu.", SureDakika = 90, Ucret = 2500m });
            await db.SaveChangesAsync();
        }

        if (await db.Veterinerler.AnyAsync()) return;

        var hizmetler = await db.Hizmetler.ToDictionaryAsync(h => h.Ad);
        var dahiliye = await db.UzmanlikAlanlari.FirstOrDefaultAsync(u => u.Ad == "Dahiliye")
                       ?? new UzmanlikAlani { Ad = "Dahiliye" };
        var cerrahi = await db.UzmanlikAlanlari.FirstOrDefaultAsync(u => u.Ad == "Cerrahi")
                      ?? new UzmanlikAlani { Ad = "Cerrahi" };

        var ayse = new Veteriner
        {
            Ad = "Ayşe", Soyad = "Yılmaz", Unvan = "Vet. Hek.",
            Biyografi = "Kedi ve köpek dahiliyesi üzerine çalışır."
        };
        ayse.UzmanlikAlanlari.Add(dahiliye);
        foreach (var ad in new[] { "Genel Muayene", "Aşı Uygulaması", "Kan Tahlili" })
            if (hizmetler.TryGetValue(ad, out var h)) ayse.Hizmetler.Add(h);

        var mehmet = new Veteriner
        {
            Ad = "Mehmet", Soyad = "Demir", Unvan = "Vet. Hek.",
            Biyografi = "Cerrahi operasyonlar ve diş sağlığı."
        };
        mehmet.UzmanlikAlanlari.Add(cerrahi);
        foreach (var ad in new[] { "Genel Muayene", "Diş Bakımı", "Kısırlaştırma" })
            if (hizmetler.TryGetValue(ad, out var h)) mehmet.Hizmetler.Add(h);

        foreach (var vet in new[] { ayse, mehmet })
        {
            // Hafta içi 09:00-12:00 ve 13:00-17:00, Cumartesi 10:00-14:00
            foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            {
                vet.Musaitlikler.Add(new Musaitlik { Gun = gun, BaslangicSaati = new TimeOnly(9, 0), BitisSaati = new TimeOnly(12, 0) });
                vet.Musaitlikler.Add(new Musaitlik { Gun = gun, BaslangicSaati = new TimeOnly(13, 0), BitisSaati = new TimeOnly(17, 0) });
            }
            vet.Musaitlikler.Add(new Musaitlik { Gun = DayOfWeek.Saturday, BaslangicSaati = new TimeOnly(10, 0), BitisSaati = new TimeOnly(14, 0) });
        }

        db.Veterinerler.AddRange(ayse, mehmet);
        await db.SaveChangesAsync();
    }
}
