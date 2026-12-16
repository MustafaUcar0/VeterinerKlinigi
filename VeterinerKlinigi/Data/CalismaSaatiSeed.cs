using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

/// <summary>
/// Kliniğin varsayılan çalışma saatlerini ekler. Bu kayıtlar olmadan klinik her gün
/// kapalı sayılır ve randevu alınamaz. Tabloda kayıt varsa hiçbir şey değiştirilmez.
/// </summary>
public static class CalismaSaatiSeed
{
    public static async Task BaslatAsync(ApplicationDbContext db)
    {
        if (await db.CalismaSaatleri.AnyAsync()) return;

        foreach (var gun in Enum.GetValues<DayOfWeek>())
        {
            var cumartesi = gun == DayOfWeek.Saturday;
            db.CalismaSaatleri.Add(new CalismaSaati
            {
                Gun = gun,
                AcilisSaati = new TimeOnly(cumartesi ? 10 : 9, 0),
                KapanisSaati = new TimeOnly(cumartesi ? 14 : 18, 0),
                Kapali = gun == DayOfWeek.Sunday
            });
        }

        await db.SaveChangesAsync();
    }
}
