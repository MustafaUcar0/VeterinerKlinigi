using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

/// <summary>
/// Çalışma saati tanımı olmayan kliniklere varsayılan haftalık çalışma saatlerini ekler.
/// Saati olmayan klinik her gün kapalı sayılır ve randevu alınamaz. Mevcut kayıtlar değiştirilmez.
/// </summary>
public static class CalismaSaatiSeed
{
    public static async Task BaslatAsync(ApplicationDbContext db)
    {
        var klinikIdleri = await db.Klinikler.Select(k => k.Id).ToListAsync();
        foreach (var klinikId in klinikIdleri)
        {
            if (await db.CalismaSaatleri.AnyAsync(c => c.KlinikId == klinikId)) continue;
            foreach (var c in Varsayilan(klinikId)) db.CalismaSaatleri.Add(c);
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Pazartesi-Cuma 09:00-18:00, Cumartesi 10:00-14:00, Pazar kapalı.</summary>
    public static IEnumerable<CalismaSaati> Varsayilan(int klinikId)
    {
        foreach (var gun in Enum.GetValues<DayOfWeek>())
        {
            var cumartesi = gun == DayOfWeek.Saturday;
            yield return new CalismaSaati
            {
                KlinikId = klinikId,
                Gun = gun,
                AcilisSaati = new TimeOnly(cumartesi ? 10 : 9, 0),
                KapanisSaati = new TimeOnly(cumartesi ? 14 : 18, 0),
                Kapali = gun == DayOfWeek.Sunday
            };
        }
    }
}
