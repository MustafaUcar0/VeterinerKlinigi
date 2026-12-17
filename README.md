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

### Tamamlanan Özellikler

Kimlik ve roller: ASP.NET Core Identity ile giriş ve çıkış; Admin, Veteriner ve Üye rolleri açılışta otomatik oluşturulur.

Admin paneli (Area): Hizmet ve Veteriner CRUD, veterinerin haftalık müsaitlik saatleri, veterinere giriş hesabı oluşturma.

Randevu: Üye hayvan, hizmet ve veteriner seçerek randevu alır. RandevuService hizmet süresini de hesaba katarak çalışma saati, veteriner müsaitliği ve mevcut randevularla çakışmayı kontrol eder. Randevu Bekliyor durumunda oluşur; Admin veya ilgili veteriner onaylar, reddeder ya da tamamlar.

Evcil hayvanlar: Üye yalnızca kendi hayvanlarını yönetir; URL'deki id değiştirilerek başkasının kaydına erişilemez.

MCP sunucusu: 5 araç (2'si veri yazar), Bearer token ile korunur ve MVC ile aynı servis katmanını kullanır.

Doğrulama: Data annotation ile sunucu tarafı, jQuery Validation ile istemci tarafı doğrulama.

Veri güvenliği: Bağlantı dizesinde parola ve API anahtarı bulunmaz. Yetki kontrolleri kullanıcı kimliği üzerinden yapılır.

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

## ER Diyagramı

Aşağıdaki diyagram `Models` klasöründeki sınıflardan ve `Data/ApplicationDbContext.cs` dosyasındaki Fluent API ilişkilerinden hazırlanmıştır. Identity'nin kendi tabloları (AspNetRoles vb.) gösterilmemiştir; çoka-çok ilişkiler veritabanında `VeterinerUzmanliklari` ve `VeterinerHizmetleri` ara tablolarıyla tutulur.

```mermaid
erDiagram
    ApplicationUser ||--o{ EvcilHayvan : "sahibidir"
    ApplicationUser |o--o| Veteriner : "hesabıdır"
    EvcilHayvan ||--o{ AsiKaydi : "aşı kaydı"
    EvcilHayvan ||--o{ Randevu : "randevu alır"
    Hizmet ||--o{ Randevu : "verilir"
    Veteriner ||--o{ Randevu : "randevuya bakar"
    Veteriner ||--o{ Musaitlik : "müsaitlik"
    Veteriner }o--o{ UzmanlikAlani : "uzmanlık"
    Veteriner }o--o{ Hizmet : "verebilir"
    Randevu ||--o| MuayeneNotu : "muayene notu"

    ApplicationUser {
        string Id PK
        string Ad
        string Soyad
        string Email
        DateTime KayitTarihi
    }
    EvcilHayvan {
        int Id PK
        string Ad
        HayvanTuru Tur
        string Irk
        Cinsiyet Cinsiyet
        DateOnly DogumTarihi
        decimal Kilo
        string Notlar
        string SahipId FK
    }
    Veteriner {
        int Id PK
        string Ad
        string Soyad
        string Unvan
        string Telefon
        string Eposta
        string Biyografi
        bool Aktif
        string KullaniciId FK
    }
    UzmanlikAlani {
        int Id PK
        string Ad UK
        string Aciklama
    }
    Hizmet {
        int Id PK
        string Ad UK
        string Aciklama
        int SureDakika
        decimal Ucret
        bool Aktif
    }
    Musaitlik {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeOnly BaslangicSaati
        TimeOnly BitisSaati
    }
    CalismaSaati {
        int Id PK
        DayOfWeek Gun UK
        TimeOnly AcilisSaati
        TimeOnly KapanisSaati
        bool Kapali
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        DateTime BaslangicZamani
        DateTime BitisZamani
        RandevuDurumu Durum
        string UyeNotu
        string RedNedeni
        DateTime OlusturulmaTarihi
    }
    MuayeneNotu {
        int Id PK
        int RandevuId FK
        string Teshis
        string Tedavi
        string Recete
        decimal OlculenKilo
        DateTime OlusturulmaTarihi
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateOnly UygulamaTarihi
        DateOnly SonrakiDozTarihi
        string Notlar
    }
```

`CalismaSaati` tablosu kliniğin genel çalışma saatlerini tutar ve başka bir tabloya bağlı değildir.

## Kurulum ve Çalıştırma

1. Gereksinimler: .NET 10 SDK
2. Projeyi klonlayın: git clone https://github.com/MustafaUcar0/VeterinerKlinigi.git
3. VeterinerKlinigi klasörüne girin.
4. `Migrations` klasörü yoksa ilk migration'ı oluşturun: `dotnet tool install --global dotnet-ef` ve ardından `dotnet ef migrations add IlkKurulum` (daha önce `dotnet run` ile `VeterinerKlinigi.db` oluştuysa bu dosyayı silin)
5. Çalıştırın: `dotnet run`

Uygulama açılışta bekleyen migration'ları uygular; rolleri, admin hesabını ve varsayılan klinik çalışma saatlerini (hafta içi 09:00-18:00, Cumartesi 10:00-14:00, Pazar kapalı) oluşturur.

Veritabanı SQLite kullanır; bağlantı dizesi appsettings.json içindeki DefaultConnection değeridir (parola içermez).

## Roller

- **Admin:** hizmet ve veteriner yönetimi, tüm randevuları onaylama/reddetme
- **Veteriner:** kendi randevularını onaylama, reddetme ve tamamlama
- **Üye:** kendi evcil hayvanlarını ekleme, düzenleme ve silme; hayvanının aşı ve randevu geçmişini görüntüleme; randevu alma ve iptal etme. Üyeler yalnızca kendi hayvanlarına ve randevularına erişebilir.

## İlk Kullanım

1. Varsayılan admin hesabı `ogrencinumarasi@sakarya.edu.tr` / `sau` ile **Giriş** sayfasından oturum açın.
2. **Yönetim > Hizmetler** bölümünden hizmetleri ekleyin.
3. **Yönetim > Veterinerler** bölümünden veteriner ekleyin; detay sayfasında müsaitlik saatlerini tanımlayın ve giriş hesabı oluşturun.

## MCP Sunucusu

MCP uç noktası `/mcp` adresindedir (Streamable HTTP) ve Bearer token ister. Token, `POST /api/kimlik/giris` adresine `{"eposta": "...", "sifre": "..."}` gönderilerek alınır; yanıttaki `accessToken` değeri `Authorization: Bearer <token>` başlığıyla kullanılır. Araçlar MVC ile aynı servis katmanını kullanır ve yalnızca giriş yapan kullanıcının verisiyle çalışır.

| Araç | Açıklama | Veri yazar |
|---|---|---|
| `uygun_saatler` | Veteriner, hizmet ve gün için boş randevu saatlerini listeler | Hayır |
| `randevularim` | Üyenin kendi randevularını listeler | Hayır |
| `randevu_olustur` | Üyenin kendi hayvanı için "Bekliyor" durumunda randevu oluşturur | Evet |
| `randevu_iptal` | Üyenin kendi randevusunu iptal eder | Evet |

## Üye Kaydı, Aşı Takvimi ve Muayene Notu

- **Üye Ol** sayfasından kayıt olan kullanıcı otomatik olarak `Uye` rolünü alır ve giriş yapmış olur.
- **Aşı Takvimi** (`/AsiKaydi`): üye kendi hayvanlarının aşı kayıtlarını ekler, düzenler, siler. Sonraki dozu geçen aşılar "Gecikmiş", 30 gün içinde gelenler "Yaklaşıyor" olarak işaretlenir. Başka bir üyenin kaydına erişim `404` döner.
- **Muayene notu**: Admin ya da ilgili veteriner, **tamamlanan** randevu için `Randevu Yönetimi` ekranından muayene notu yazar/düzenler; not üyenin randevu detayında görünür.

## REST API

JSON döner, entity yerine DTO kullanır. Giriş gerektiren uçlar çerez ya da `Authorization: Bearer <token>` ile çalışır (token için MCP bölümüne bakın). Aynı iş kuralları MVC ve MCP ile ortak `IRandevuService` üzerinden işler.

| Uç | Yetki | Açıklama | Kodlar |
|---|---|---|---|
| `GET /api/hizmetler?ara=&minUcret=&maxUcret=&maxSure=` | Herkes | Aktif hizmetleri filtreler (LINQ) | 200, 400 |
| `GET /api/hizmetler/{id}` | Herkes | Tek hizmet | 200, 404 |
| `GET /api/veterinerler?ara=&hizmetId=&uzmanlik=` | Herkes | Aktif veterinerleri filtreler | 200 |
| `GET /api/veterinerler/{id}` | Herkes | Tek veteriner | 200, 404 |
| `GET /api/veterinerler/{id}/uygun-saatler?hizmetId=&tarih=` | Herkes | Boş saatler | 200, 400, 404 |
| `GET /api/randevular?durum=&baslangic=&bitis=` | Giriş yapmış | Kullanıcının görebildiği randevular | 200, 400, 401 |
| `GET /api/randevular/{id}` | Giriş yapmış | Tek randevu (yetkisizse 404) | 200, 401, 404 |
| `POST /api/randevular` | Uye | Randevu oluşturur ("Bekliyor") | 201, 400, 401, 403 |
| `POST /api/randevular/{id}/iptal` | Uye | Kendi randevusunu iptal eder | 204, 404, 409 |
| `POST /api/randevular/{id}/onayla`, `/reddet`, `/tamamla` | Admin, Veteriner | Durum geçişleri | 204, 403, 404, 409 |
| `PUT /api/randevular/{id}/muayene-notu` | Admin, Veteriner | Muayene notu yazar | 204, 400, 403, 404, 409 |
| `GET /api/asi-takvimi?gun=30` | Uye | Yaklaşan/geciken aşılar | 200, 400, 401 |

MCP sunucusuna `asi_takvimi` aracı da eklenmiştir (toplam 5 araç).
