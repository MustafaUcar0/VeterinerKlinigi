using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

/// <summary>
/// Uygulamanın EF Core veritabanı bağlamı (code-first, SQLite).
/// Identity tabloları (AspNetUsers, AspNetRoles ...) IdentityDbContext'ten gelir;
/// klinik tabloları ve aralarındaki ilişkiler aşağıda Fluent API ile tanımlanır.
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<UzmanlikAlani> UzmanlikAlanlari => Set<UzmanlikAlani>();
    public DbSet<Musaitlik> Musaitlikler => Set<Musaitlik>();
    public DbSet<CalismaSaati> CalismaSaatleri => Set<CalismaSaati>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<MuayeneNotu> MuayeneNotlari => Set<MuayeneNotu>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite decimal türünü yerel olarak desteklemez; decimal sütunlarda
        // LINQ ile sıralama/karşılaştırma (ör. ücrete göre filtreleme) yapılabilmesi
        // için değerler veritabanında double (REAL) olarak saklanır.
        configurationBuilder.Properties<decimal>().HaveConversion<double>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity tablolarının yapılandırması için önce temel sınıf çağrılmalı.
        base.OnModelCreating(builder);

        // ---------- Üye (ApplicationUser) -> EvcilHayvan : bire-çok ----------
        builder.Entity<EvcilHayvan>(e =>
        {
            e.HasOne(h => h.Sahip)
             .WithMany(u => u.EvcilHayvanlar)
             .HasForeignKey(h => h.SahipId)
             .IsRequired()
             // Kullanıcı silinirse hayvanların ve geçmiş kayıtların sessizce
             // silinmemesi için kısıtlanır.
             .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(h => new { h.SahipId, h.Ad });
        });

        // ---------- EvcilHayvan -> AsiKaydi : bire-çok ----------
        builder.Entity<AsiKaydi>(e =>
        {
            e.HasOne(a => a.EvcilHayvan)
             .WithMany(h => h.AsiKayitlari)
             .HasForeignKey(a => a.EvcilHayvanId)
             .OnDelete(DeleteBehavior.Cascade);

            // Aşı takvimi sorguları (yaklaşan dozlar) için
            e.HasIndex(a => a.SonrakiDozTarihi);
        });

        // ---------- Veteriner ----------
        builder.Entity<Veteriner>(e =>
        {
            // Veteriner kaydı isteğe bağlı olarak bir kullanıcı hesabına bağlanır (bire-bir).
            e.HasOne(v => v.Kullanici)
             .WithOne(u => u.Veteriner)
             .HasForeignKey<Veteriner>(v => v.KullaniciId)
             .OnDelete(DeleteBehavior.SetNull);

            // Veteriner <-> UzmanlikAlani : çoka-çok
            e.HasMany(v => v.UzmanlikAlanlari)
             .WithMany(u => u.Veterinerler)
             .UsingEntity(j => j.ToTable("VeterinerUzmanliklari"));

            // Veteriner <-> Hizmet : çoka-çok (veterinerin verebildiği hizmetler)
            e.HasMany(v => v.Hizmetler)
             .WithMany(h => h.Veterinerler)
             .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));
        });

        builder.Entity<UzmanlikAlani>()
               .HasIndex(u => u.Ad)
               .IsUnique();

        // ---------- Klinik -> Hizmet / Veteriner / CalismaSaati : bire-çok ----------
        // Klinik varsayılan (Id = 1) kayıtla başlar; mevcut kayıtlar bu kliniğe bağlanır.
        builder.Entity<Klinik>().HasData(new Klinik
        {
            Id = 1,
            Ad = "Merkez Veteriner Kliniği",
            Adres = "Esentepe Kampüsü, Serdivan / Sakarya",
            Telefon = "0264 000 00 00",
            Eposta = "merkez@veterinerklinigi.example",
            Aciklama = "Muayene, aşı, cerrahi ve bakım hizmetleri.",
            Aktif = true
        });

        builder.Entity<Hizmet>(e =>
        {
            e.HasOne(h => h.Klinik)
             .WithMany(k => k.Hizmetler)
             .HasForeignKey(h => h.KlinikId)
             .OnDelete(DeleteBehavior.Restrict);

            // Hizmet adı klinik içinde benzersizdir
            e.HasIndex(h => new { h.KlinikId, h.Ad }).IsUnique();
        });

        builder.Entity<Veteriner>()
               .HasOne(v => v.Klinik)
               .WithMany(k => k.Veterinerler)
               .HasForeignKey(v => v.KlinikId)
               .OnDelete(DeleteBehavior.Restrict);

        // ---------- Veteriner -> Musaitlik : bire-çok ----------
        builder.Entity<Musaitlik>(e =>
        {
            e.HasOne(m => m.Veteriner)
             .WithMany(v => v.Musaitlikler)
             .HasForeignKey(m => m.VeterinerId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(m => new { m.VeterinerId, m.Gun });
        });

        // ---------- Klinik çalışma saatleri : klinik başına her gün için tek kayıt ----------
        builder.Entity<CalismaSaati>(e =>
        {
            e.HasOne(c => c.Klinik)
             .WithMany(k => k.CalismaSaatleri)
             .HasForeignKey(c => c.KlinikId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(c => new { c.KlinikId, c.Gun }).IsUnique();
        });

        // ---------- Randevu ----------
        builder.Entity<Randevu>(e =>
        {
            // Randevu geçmişi korunmalı: hayvan, hizmet ya da veteriner
            // silinirken bağlı randevular varsa silme işlemi engellenir.
            e.HasOne(r => r.EvcilHayvan)
             .WithMany(h => h.Randevular)
             .HasForeignKey(r => r.EvcilHayvanId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(r => r.Hizmet)
             .WithMany(h => h.Randevular)
             .HasForeignKey(r => r.HizmetId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(r => r.Veteriner)
             .WithMany(v => v.Randevular)
             .HasForeignKey(r => r.VeterinerId)
             .OnDelete(DeleteBehavior.Restrict);

            // Çakışma kontrolü veterinerin belirli zaman aralığındaki
            // randevularını sorgular; bu sorgu için bileşik indeks.
            e.HasIndex(r => new { r.VeterinerId, r.BaslangicZamani });
            e.HasIndex(r => r.Durum);
        });

        // ---------- Randevu -> MuayeneNotu : bire-bir ----------
        builder.Entity<MuayeneNotu>(e =>
        {
            e.HasOne(m => m.Randevu)
             .WithOne(r => r.MuayeneNotu)
             .HasForeignKey<MuayeneNotu>(m => m.RandevuId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
