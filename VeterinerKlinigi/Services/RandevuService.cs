using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.Enums;

namespace VeterinerKlinigi.Services;

public class RandevuService : IRandevuService
{
    // Uygun saat önerilirken kullanılan adım (dakika)
    private const int SlotAraligiDakika = 15;

    // Çakışma hesabında yer kaplayan durumlar
    private static readonly RandevuDurumu[] AktifDurumlar = { RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi };

    private readonly ApplicationDbContext _db;

    public RandevuService(ApplicationDbContext db) => _db = db;

    public async Task<List<DateTime>> UygunSaatleriGetirAsync(int veterinerId, int hizmetId, DateOnly tarih)
    {
        var sonuc = new List<DateTime>();

        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif);
        if (hizmet is null) return sonuc;

        // Veteriner, hizmetin verildiği klinikte çalışmalıdır
        var veterinerKlinikId = await _db.Veterinerler.AsNoTracking()
            .Where(v => v.Id == veterinerId && v.Aktif)
            .Select(v => (int?)v.KlinikId)
            .FirstOrDefaultAsync();
        if (veterinerKlinikId != hizmet.KlinikId) return sonuc;

        var gun = tarih.DayOfWeek;
        var calisma = await _db.CalismaSaatleri.AsNoTracking()
            .FirstOrDefaultAsync(c => c.KlinikId == hizmet.KlinikId && c.Gun == gun);
        if (calisma is null || calisma.Kapali) return sonuc;

        var musaitlikler = await _db.Musaitlikler.AsNoTracking()
            .Where(m => m.VeterinerId == veterinerId && m.Gun == gun)
            .ToListAsync();

        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);
        var mevcut = await _db.Randevular.AsNoTracking()
            .Where(r => r.VeterinerId == veterinerId
                        && AktifDurumlar.Contains(r.Durum)
                        && r.BaslangicZamani < gunSonu && r.BitisZamani > gunBasi)
            .Select(r => new { r.BaslangicZamani, r.BitisZamani })
            .ToListAsync();

        var simdi = DateTime.Now;
        var sure = TimeSpan.FromMinutes(hizmet.SureDakika);

        foreach (var m in musaitlikler)
        {
            // Aralık, kliniğin çalışma saatleriyle kesişen kısımla sınırlanır
            var bas = m.BaslangicSaati > calisma.AcilisSaati ? m.BaslangicSaati : calisma.AcilisSaati;
            var bit = m.BitisSaati < calisma.KapanisSaati ? m.BitisSaati : calisma.KapanisSaati;

            var slot = tarih.ToDateTime(bas);
            var son = tarih.ToDateTime(bit);

            while (slot + sure <= son)
            {
                var slotBitis = slot + sure;
                var cakisiyor = mevcut.Any(r => r.BaslangicZamani < slotBitis && r.BitisZamani > slot);
                if (!cakisiyor && slot > simdi && !sonuc.Contains(slot))
                    sonuc.Add(slot);
                slot = slot.AddMinutes(SlotAraligiDakika);
            }
        }

        return sonuc.OrderBy(s => s).ToList();
    }

    public async Task<string?> UygunsuzlukNedeniAsync(int veterinerId, int hizmetId, DateTime baslangic, int? haricRandevuId = null)
    {
        if (baslangic <= DateTime.Now)
            return "Geçmiş bir zamana randevu alınamaz.";

        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet is null || !hizmet.Aktif)
            return "Seçilen hizmet bulunamadı veya aktif değil.";

        var veteriner = await _db.Veterinerler.AsNoTracking()
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (veteriner is null || !veteriner.Aktif)
            return "Seçilen veteriner bulunamadı veya aktif değil.";

        if (!veteriner.Hizmetler.Any(h => h.Id == hizmetId))
            return "Seçilen veteriner bu hizmeti vermiyor.";

        if (veteriner.KlinikId != hizmet.KlinikId)
            return "Seçilen veteriner, hizmetin verildiği klinikte çalışmıyor.";

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        if (bitis.Date != baslangic.Date)
            return "Randevu gece yarısını geçemez.";

        var gun = baslangic.DayOfWeek;
        var bas = TimeOnly.FromDateTime(baslangic);
        var bit = TimeOnly.FromDateTime(bitis);

        // 1) Klinik çalışma saatleri
        var calisma = await _db.CalismaSaatleri.AsNoTracking()
            .FirstOrDefaultAsync(c => c.KlinikId == hizmet.KlinikId && c.Gun == gun);
        if (calisma is null || calisma.Kapali)
            return "Klinik seçilen günde kapalıdır.";
        if (bas < calisma.AcilisSaati || bit > calisma.KapanisSaati)
            return $"Randevu klinik çalışma saatleri ({calisma.AcilisSaati:HH\\:mm}-{calisma.KapanisSaati:HH\\:mm}) içinde olmalıdır.";

        // 2) Veteriner müsaitliği (randevunun tamamı tek bir müsaitlik aralığına sığmalı)
        var musaitMi = await _db.Musaitlikler.AsNoTracking()
            .AnyAsync(m => m.VeterinerId == veterinerId && m.Gun == gun
                           && m.BaslangicSaati <= bas && m.BitisSaati >= bit);
        if (!musaitMi)
            return "Veteriner seçilen saat aralığında müsait değil.";

        // 3) Mevcut randevularla çakışma (hizmet süresi dahil)
        var cakisma = await _db.Randevular.AsNoTracking()
            .AnyAsync(r => r.VeterinerId == veterinerId
                           && r.Id != haricRandevuId
                           && AktifDurumlar.Contains(r.Durum)
                           && r.BaslangicZamani < bitis && r.BitisZamani > baslangic);
        if (cakisma)
            return "Veterinerin bu saatte başka bir randevusu var.";

        return null;
    }

    public async Task<RandevuSonuc> OlusturAsync(string uyeId, int evcilHayvanId, int hizmetId, int veterinerId,
        DateTime baslangic, string? uyeNotu)
    {
        // Sahiplik kontrolü: hayvan, randevuyu alan üyeye ait olmalı
        var hayvanSahibi = await _db.EvcilHayvanlar.AsNoTracking()
            .AnyAsync(h => h.Id == evcilHayvanId && h.SahipId == uyeId);
        if (!hayvanSahibi)
            return RandevuSonuc.Hatali("Seçilen evcil hayvan size ait değil.");

        // MCP gibi form dışından gelen isteklerde de uzunluk sınırı uygulanır
        if (uyeNotu?.Trim().Length > 500)
            return RandevuSonuc.Hatali("Not en fazla 500 karakter olabilir.");

        var neden = await UygunsuzlukNedeniAsync(veterinerId, hizmetId, baslangic);
        if (neden is not null)
            return RandevuSonuc.Hatali(neden);

        var sure = await _db.Hizmetler.Where(h => h.Id == hizmetId).Select(h => h.SureDakika).FirstAsync();

        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            BaslangicZamani = baslangic,
            BitisZamani = baslangic.AddMinutes(sure),
            Durum = RandevuDurumu.Bekliyor,
            UyeNotu = string.IsNullOrWhiteSpace(uyeNotu) ? null : uyeNotu.Trim(),
            OlusturulmaTarihi = DateTime.Now
        };

        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();
        return RandevuSonuc.Ok(randevu);
    }

    public async Task<RandevuSonuc> OnaylaAsync(int randevuId, string kullaniciId, bool adminMi)
    {
        var (randevu, hata) = await YonetilebilirRandevuAsync(randevuId, kullaniciId, adminMi);
        if (randevu is null) return RandevuSonuc.Hatali(hata!);

        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return RandevuSonuc.Hatali("Yalnızca bekleyen randevular onaylanabilir.");

        // Onay anında da çakışma yeniden denetlenir (bu arada başka randevu onaylanmış olabilir)
        var neden = await UygunsuzlukNedeniAsync(randevu.VeterinerId, randevu.HizmetId, randevu.BaslangicZamani, randevu.Id);
        if (neden is not null)
            return RandevuSonuc.Hatali(neden);

        randevu.Durum = RandevuDurumu.Onaylandi;
        randevu.RedNedeni = null;
        await _db.SaveChangesAsync();
        return RandevuSonuc.Ok(randevu);
    }

    public async Task<RandevuSonuc> ReddetAsync(int randevuId, string kullaniciId, bool adminMi, string? redNedeni)
    {
        var (randevu, hata) = await YonetilebilirRandevuAsync(randevuId, kullaniciId, adminMi);
        if (randevu is null) return RandevuSonuc.Hatali(hata!);

        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return RandevuSonuc.Hatali("Yalnızca bekleyen randevular reddedilebilir.");

        if (redNedeni?.Trim().Length > 300)
            return RandevuSonuc.Hatali("Red nedeni en fazla 300 karakter olabilir.");

        randevu.Durum = RandevuDurumu.Reddedildi;
        randevu.RedNedeni = string.IsNullOrWhiteSpace(redNedeni) ? null : redNedeni.Trim();
        await _db.SaveChangesAsync();
        return RandevuSonuc.Ok(randevu);
    }

    public async Task<RandevuSonuc> IptalEtAsync(int randevuId, string uyeId)
    {
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        // Başkasının randevusu "bulunamadı" gibi davranır (id tahmin edilerek bilgi sızmasın)
        if (randevu?.EvcilHayvan is null || randevu.EvcilHayvan.SahipId != uyeId)
            return RandevuSonuc.Hatali("Randevu bulunamadı.");

        if (randevu.Durum is not (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi))
            return RandevuSonuc.Hatali("Bu randevu iptal edilemez.");

        randevu.Durum = RandevuDurumu.IptalEdildi;
        await _db.SaveChangesAsync();
        return RandevuSonuc.Ok(randevu);
    }

    public async Task<RandevuSonuc> TamamlaAsync(int randevuId, string kullaniciId, bool adminMi)
    {
        var (randevu, hata) = await YonetilebilirRandevuAsync(randevuId, kullaniciId, adminMi);
        if (randevu is null) return RandevuSonuc.Hatali(hata!);

        if (randevu.Durum != RandevuDurumu.Onaylandi)
            return RandevuSonuc.Hatali("Yalnızca onaylanmış randevular tamamlanabilir.");

        randevu.Durum = RandevuDurumu.Tamamlandi;
        await _db.SaveChangesAsync();
        return RandevuSonuc.Ok(randevu);
    }

    public async Task<RandevuSonuc> MuayeneNotuKaydetAsync(int randevuId, string kullaniciId, bool adminMi,
        string teshis, string? tedavi, string? recete, decimal? olculenKilo)
    {
        var randevu = await _db.Randevular
            .Include(r => r.Veteriner)
            .Include(r => r.MuayeneNotu)
            .FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null)
            return RandevuSonuc.Hatali("Randevu bulunamadı.");

        if (!adminMi && randevu.Veteriner?.KullaniciId != kullaniciId)
            return RandevuSonuc.Hatali("Bu randevuyu yönetme yetkiniz yok.");

        if (randevu.Durum != RandevuDurumu.Tamamlandi)
            return RandevuSonuc.Hatali("Muayene notu yalnızca tamamlanan randevulara yazılır.");

        teshis = (teshis ?? string.Empty).Trim();
        tedavi = string.IsNullOrWhiteSpace(tedavi) ? null : tedavi.Trim();
        recete = string.IsNullOrWhiteSpace(recete) ? null : recete.Trim();

        if (teshis.Length == 0) return RandevuSonuc.Hatali("Teşhis / bulgular zorunludur.");
        if (teshis.Length > 1000) return RandevuSonuc.Hatali("Teşhis en fazla 1000 karakter olabilir.");
        if (tedavi?.Length > 1000) return RandevuSonuc.Hatali("Tedavi en fazla 1000 karakter olabilir.");
        if (recete?.Length > 500) return RandevuSonuc.Hatali("Reçete en fazla 500 karakter olabilir.");
        if (olculenKilo is <= 0 or > 1000) return RandevuSonuc.Hatali("Kilo 0.01-1000 kg arasında olmalıdır.");

        var muayene = randevu.MuayeneNotu;
        if (muayene is null)
        {
            muayene = new MuayeneNotu { RandevuId = randevu.Id };
            _db.MuayeneNotlari.Add(muayene);
        }

        muayene.Teshis = teshis;
        muayene.Tedavi = tedavi;
        muayene.Recete = recete;
        muayene.OlculenKilo = olculenKilo;
        await _db.SaveChangesAsync();
        return RandevuSonuc.Ok(randevu);
    }

    public async Task<RandevuSonuc> GuncelleAsync(int randevuId, string uyeId, DateTime baslangic, string? uyeNotu)
    {
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        // Başkasının randevusu "bulunamadı" gibi davranır
        if (randevu?.EvcilHayvan is null || randevu.EvcilHayvan.SahipId != uyeId)
            return RandevuSonuc.Hatali("Randevu bulunamadı.");

        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return RandevuSonuc.Hatali("Yalnızca onay bekleyen randevular düzenlenebilir.");

        if (uyeNotu?.Trim().Length > 500)
            return RandevuSonuc.Hatali("Not en fazla 500 karakter olabilir.");

        var neden = await UygunsuzlukNedeniAsync(randevu.VeterinerId, randevu.HizmetId, baslangic, randevu.Id);
        if (neden is not null)
            return RandevuSonuc.Hatali(neden);

        var sure = await _db.Hizmetler.Where(h => h.Id == randevu.HizmetId).Select(h => h.SureDakika).FirstAsync();
        randevu.BaslangicZamani = baslangic;
        randevu.BitisZamani = baslangic.AddMinutes(sure);
        randevu.UyeNotu = string.IsNullOrWhiteSpace(uyeNotu) ? null : uyeNotu.Trim();
        await _db.SaveChangesAsync();
        return RandevuSonuc.Ok(randevu);
    }

    public async Task<RandevuSonuc> SilAsync(int randevuId, string kullaniciId, bool adminMi)
    {
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (randevu is null)
            return RandevuSonuc.Hatali("Randevu bulunamadı.");

        if (!adminMi)
        {
            if (randevu.EvcilHayvan?.SahipId != kullaniciId)
                return RandevuSonuc.Hatali("Randevu bulunamadı.");
            if (randevu.Durum is not (RandevuDurumu.Reddedildi or RandevuDurumu.IptalEdildi))
                return RandevuSonuc.Hatali("Yalnızca reddedilmiş ya da iptal edilmiş randevular silinebilir.");
        }

        _db.Randevular.Remove(randevu);   // muayene notu ilişkisi Cascade ile silinir
        await _db.SaveChangesAsync();
        return RandevuSonuc.Ok(randevu);
    }

    public async Task<List<UygunVeteriner>> UygunVeterinerleriGetirAsync(int hizmetId, DateOnly tarih)
    {
        var klinikId = await _db.Hizmetler.AsNoTracking()
            .Where(h => h.Id == hizmetId).Select(h => (int?)h.KlinikId).FirstOrDefaultAsync();
        var veterinerler = await _db.Veterinerler.AsNoTracking()
            .Where(v => v.Aktif && v.KlinikId == klinikId && v.Hizmetler.Any(h => h.Id == hizmetId))
            .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
            .Select(v => new { v.Id, v.Ad, v.Soyad, v.Unvan })
            .ToListAsync();

        var sonuc = new List<UygunVeteriner>();
        foreach (var v in veterinerler)
        {
            var saatler = await UygunSaatleriGetirAsync(v.Id, hizmetId, tarih);
            sonuc.Add(new UygunVeteriner(v.Id, v.Ad + " " + v.Soyad, v.Unvan,
                saatler.Select(s => s.ToString("HH:mm")).ToList()));
        }
        return sonuc;
    }

    public async Task<List<HizmetRaporSatiri>> HizmetRaporuAsync(DateOnly? baslangic, DateOnly? bitis)
    {
        var sorgu = _db.Randevular.AsNoTracking()
            .Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi);
        if (baslangic is not null)
        {
            var bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= bas);
        }
        if (bitis is not null)
        {
            var bit = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani < bit);
        }

        // SQLite decimal toplamını desteklemediği için toplam bellekte hesaplanır
        var satirlar = await sorgu
            .Select(r => new { r.HizmetId, HizmetAdi = r.Hizmet!.Ad, r.Hizmet.Ucret, r.Durum })
            .ToListAsync();

        return satirlar
            .GroupBy(r => new { r.HizmetId, r.HizmetAdi })
            .Select(g => new HizmetRaporSatiri(g.Key.HizmetId, g.Key.HizmetAdi,
                g.Count(),
                g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                g.Count(r => r.Durum == RandevuDurumu.Bekliyor),
                g.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret)))
            .OrderByDescending(x => x.Ciro).ThenByDescending(x => x.ToplamRandevu)
            .ToList();
    }

    public async Task<HayvanAsiOzeti?> HayvanAsiGecmisiAsync(string uyeId, string hayvanAdi)
    {
        hayvanAdi = (hayvanAdi ?? string.Empty).Trim();
        if (hayvanAdi.Length == 0) return null;

        // Yalnızca üyenin kendi hayvanları aranır; ad büyük/küçük harf ayrımı yapmaz
        var hayvanlar = await _db.EvcilHayvanlar.AsNoTracking()
            .Where(h => h.SahipId == uyeId)
            .ToListAsync();
        var hayvan = hayvanlar.FirstOrDefault(h =>
            string.Equals(h.Ad, hayvanAdi, StringComparison.CurrentCultureIgnoreCase));
        if (hayvan is null) return null;

        var kayitlar = await _db.AsiKayitlari.AsNoTracking()
            .Where(a => a.EvcilHayvanId == hayvan.Id)
            .OrderBy(a => a.UygulamaTarihi)
            .ToListAsync();

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var gecmis = kayitlar.Where(a => a.UygulamaTarihi <= bugun).ToList();
        var yaklasan = kayitlar.Where(a => a.SonrakiDozTarihi != null)
            .OrderBy(a => a.SonrakiDozTarihi).ToList();
        return new HayvanAsiOzeti(hayvan.Id, hayvan.Ad, gecmis, yaklasan);
    }

    public Task<List<Hizmet>> HizmetleriListeleAsync() =>
        _db.Hizmetler.AsNoTracking().Include(h => h.Klinik)
            .Where(h => h.Aktif).OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.Ad).ToListAsync();

    public Task<List<EvcilHayvan>> UyeHayvanlariAsync(string uyeId) =>
        _db.EvcilHayvanlar.AsNoTracking().Where(h => h.SahipId == uyeId).OrderBy(h => h.Ad).ToListAsync();

    public async Task<List<AsiKaydi>> AsiTakvimiAsync(string uyeId, int gun)
    {
        var sinir = DateOnly.FromDateTime(DateTime.Today).AddDays(gun);
        return await _db.AsiKayitlari
            .Where(a => a.EvcilHayvan!.SahipId == uyeId
                        && a.SonrakiDozTarihi != null
                        && a.SonrakiDozTarihi <= sinir)
            .Include(a => a.EvcilHayvan)
            .AsNoTracking()
            .OrderBy(a => a.SonrakiDozTarihi)
            .ToListAsync();
    }

    public Task<List<Randevu>> UyeRandevulariAsync(string uyeId, RandevuDurumu? durum = null) =>
        Liste(_db.Randevular.Where(r => r.EvcilHayvan!.SahipId == uyeId), durum);

    public async Task<List<Randevu>> VeterinerRandevulariAsync(string kullaniciId, RandevuDurumu? durum = null)
    {
        var veterinerId = await _db.Veterinerler.AsNoTracking()
            .Where(v => v.KullaniciId == kullaniciId)
            .Select(v => (int?)v.Id)
            .FirstOrDefaultAsync();
        if (veterinerId is null) return new List<Randevu>();

        return await Liste(_db.Randevular.Where(r => r.VeterinerId == veterinerId), durum);
    }

    public Task<List<Randevu>> TumRandevularAsync(RandevuDurumu? durum = null) =>
        Liste(_db.Randevular, durum);

    public async Task<Randevu?> GetirAsync(int randevuId, string kullaniciId, bool adminMi)
    {
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .Include(r => r.MuayeneNotu)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null) return null;

        if (adminMi) return randevu;
        if (randevu.EvcilHayvan?.SahipId == kullaniciId) return randevu;
        if (randevu.Veteriner?.KullaniciId == kullaniciId) return randevu;
        return null;
    }

    private static async Task<List<Randevu>> Liste(IQueryable<Randevu> sorgu, RandevuDurumu? durum)
    {
        if (durum is not null)
            sorgu = sorgu.Where(r => r.Durum == durum);

        return await sorgu
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .AsNoTracking()
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();
    }

    /// <summary>Randevuyu yalnızca Admin ya da randevunun veterineri yönetebilir.</summary>
    private async Task<(Randevu? Randevu, string? Hata)> YonetilebilirRandevuAsync(int randevuId, string kullaniciId, bool adminMi)
    {
        var randevu = await _db.Randevular
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null)
            return (null, "Randevu bulunamadı.");

        if (!adminMi && randevu.Veteriner?.KullaniciId != kullaniciId)
            return (null, "Bu randevuyu yönetme yetkiniz yok.");

        return (randevu, null);
    }
}
