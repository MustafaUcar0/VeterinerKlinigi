# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| Öğrenci No | Ad Soyad | Ders Grubu |
|---|---|---|
| (eklenecek) | Mustafa Uçar | 2-A |
| (eklenecek) | Beyzanur Öztürk | 2-A |

**GitHub:** https://github.com/MustafaUcar0/VeterinerKlinigi

## Proje Hakkında

Bu proje, Sakarya Üniversitesi Web Programlama dersi (2026-2027 Güz dönemi) kapsamında geliştirilen bir Veteriner Kliniği Randevu ve Hasta Takip Sistemidir. ASP.NET Core MVC (.NET 10) ile geliştirilecek uygulama; klinik hizmetlerini, veteriner hekimleri ve uzmanlık alanlarını, evcil hayvanların muayene ve aşı geçmişini ve hayvan sahiplerinin randevularını yönetecektir.

Uygulama ayrıca REST API üzerinden raporlama sunacak ve bir yapay zekâ asistanının çağırabileceği araçları içeren bir MCP (Model Context Protocol) sunucusu barındıracaktır.

## Kullanılacak Teknolojiler

ASP.NET Core MVC (.NET 10), C#, Entity Framework Core, LINQ, ASP.NET Core Identity, ModelContextProtocol.AspNetCore, Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Proje Raporu

Veritabanı modeli (ER diyagramı), ekran görüntüleri, REST API uçları ve MCP araçları proje geliştikçe bu dosyaya eklenecektir.

### Veritabanı Modeli

Veritabanı Entity Framework Core (code-first) ile oluşturulacaktır. Modeller `VeterinerKlinigi/Models` klasöründedir ve doğrulama kuralları data annotation'larla tanımlanmıştır.

| Tablo | Açıklama |
|---|---|
| ApplicationUser | Sisteme giriş yapan kullanıcı (ASP.NET Core Identity). Üye (hayvan sahibi), veteriner ve admin rolleri bu sınıfla tutulur. |
| EvcilHayvan | Üyeye ait evcil hayvan: ad, tür, ırk, cinsiyet, doğum tarihi, kilo. |
| Veteriner | Klinikte çalışan veteriner hekim ve iletişim bilgileri. |
| UzmanlikAlani | Veterinerlerin uzmanlık alanları (cerrahi, dahiliye vb.). |
| Hizmet | Klinikte verilen hizmetler; süre (dk) ve ücret bilgisiyle. |
| Musaitlik | Veterinerin haftalık müsait olduğu saat aralıkları. |
| CalismaSaati | Kliniğin haftalık açılış-kapanış saatleri. |
| Randevu | Evcil hayvan, hizmet ve veteriner için alınan randevu ve durumu. |
| MuayeneNotu | Tamamlanan randevu için yazılan teşhis, tedavi ve reçete. |
| AsiKaydi | Evcil hayvana uygulanan aşılar ve sonraki doz tarihi. |

**İlişkiler**

- Bir üyenin birden çok evcil hayvanı olabilir (bire-çok).
- Bir evcil hayvanın birden çok aşı kaydı ve randevusu olabilir (bire-çok).
- Veteriner ile uzmanlık alanı, veteriner ile hizmet arasındaki ilişkiler çoka-çoktur.
- Bir veterinerin birden çok müsaitlik aralığı ve randevusu olabilir (bire-çok).
- Her randevunun en fazla bir muayene notu olur (bire-bir).
- Veteriner kaydı, isteğe bağlı olarak bir kullanıcı hesabına bağlanır.

**Sabit değerler (enum):** Randevu durumu (Bekliyor, Onaylandı, Reddedildi, Tamamlandı, İptal Edildi), hayvan türü ve cinsiyet.
