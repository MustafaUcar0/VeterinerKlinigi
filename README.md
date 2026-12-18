# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| Öğrenci No | Ad Soyad | Ders Grubu |
|---|---|---|
| g231210016 | Mustafa Uçar | 2-A |
| g231210093 | Beyzanur Öztürk | 2-A |

**GitHub:** https://github.com/MustafaUcar0/VeterinerKlinigi

## Proje Hakkında

Bu proje, Sakarya Üniversitesi Web Programlama dersi (2026-2027 Güz dönemi) kapsamında geliştirilen bir Veteriner Kliniği Randevu ve Hasta Takip Sistemidir. ASP.NET Core MVC (.NET 10) ile geliştirilen uygulama; klinik hizmetlerini, veteriner hekimleri ve uzmanlık alanlarını, evcil hayvanların muayene ve aşı geçmişini ve hayvan sahiplerinin randevularını yönetir.

Uygulama ayrıca REST API üzerinden hizmet, veteriner, randevu, aşı takvimi ve hizmet bazlı ciro raporu sunar; bir yapay zekâ istemcisinin çağırabileceği araçları içeren MCP (Model Context Protocol) sunucusu barındırır. Uygulama içindeki "Yapay Zekâ Asistanı" sayfası bu MCP sunucusuna bağlanan bir istemcidir.

## Kullanılacak Teknolojiler

ASP.NET Core MVC (.NET 10), C#, Entity Framework Core, LINQ, ASP.NET Core Identity, ModelContextProtocol.AspNetCore, Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Proje Raporu

### Tamamlanan Özellikler

Kimlik ve roller: ASP.NET Core Identity ile giriş ve çıkış; Admin, Veteriner ve Üye rolleri açılışta otomatik oluşturulur.

Admin paneli (Area): Klinik, Hizmet, Veteriner ve Uzmanlık Alanı CRUD; kliniğin gün gün çalışma saatleri; veterinerin haftalık müsaitlik saatleri; veterinere giriş hesabı oluşturma.

Çoklu klinik: Birden fazla veteriner kliniği tanımlanabilir. Her kliniğin kendi çalışma saatleri, hizmetleri (süre ve ücretle) ve veterinerleri vardır. Hizmet ve veteriner tek bir kliniğe bağlıdır; randevuda seçilen veteriner, hizmetin verildiği klinikte çalışmalıdır. Örnek veride Merkez Veteriner Kliniği ve Sapanca Şube Kliniği hazırdır.

Veteriner ekibi: Her hekim için birden fazla uzmanlık alanı (küçük hayvan, egzotik hayvan, cerrahi, dermatoloji, dahiliye vb.) ve verebildiği hizmetler seçilir. Ana menüdeki Ekibimiz sayfası ekibi kliniğe göre listeler.

Randevu: Üye hayvan, hizmet ve veteriner seçerek randevu alır. RandevuService hizmet süresini de hesaba katarak çalışma saati, veteriner müsaitliği ve mevcut randevularla çakışmayı kontrol eder. Randevu Bekliyor durumunda oluşur; Admin veya ilgili veteriner onaylar, reddeder ya da tamamlar.

Evcil hayvanlar: Üye yalnızca kendi hayvanlarını yönetir; URL'deki id değiştirilerek başkasının kaydına erişilemez.

MCP sunucusu: 7 araç (2'si veri yazar), Bearer token ile korunur ve MVC ile aynı servis katmanını kullanır.

Doğrulama: Data annotation ile sunucu tarafı, jQuery Validation ile istemci tarafı doğrulama.

Veri güvenliği: Bağlantı dizesinde parola ve API anahtarı bulunmaz. Yetki kontrolleri kullanıcı kimliği üzerinden yapılır.

### Veritabanı Modeli

Veritabanı Entity Framework Core **Code First** yaklaşımıyla, SQLite üzerinde oluşturulur. Modeller `VeterinerKlinigi/Models` klasöründedir ve doğrulama kuralları data annotation'larla tanımlanmıştır. Kurulumun tamamı için aşağıdaki "Veritabanı" bölümüne bakın.

| Tablo | Açıklama |
|---|---|
| ApplicationUser | Sisteme giriş yapan kullanıcı (ASP.NET Core Identity). Üye (hayvan sahibi), veteriner ve admin rolleri bu sınıfla tutulur. |
| EvcilHayvan | Üyeye ait evcil hayvan: ad, tür, ırk, cinsiyet, doğum tarihi, kilo. |
| Klinik | Veteriner kliniği: ad, adres, telefon, e-posta. Hizmet, veteriner ve çalışma saatleri kliniğe bağlıdır. |
| Veteriner | Bir kliniğe bağlı veteriner hekim ve iletişim bilgileri. |
| UzmanlikAlani | Veterinerlerin uzmanlık alanları (cerrahi, dahiliye vb.). |
| Hizmet | Klinikte verilen hizmetler; süre (dk) ve ücret bilgisiyle. |
| Musaitlik | Veterinerin haftalık müsait olduğu saat aralıkları. |
| CalismaSaati | Kliniğe ait haftalık açılış-kapanış saatleri (klinik başına gün başına bir kayıt). |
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

## Veritabanı

**Teknoloji:** Entity Framework Core 10, Code First, SQLite. Şema elle yazılmaz; C# sınıflarından ve migration'lardan üretilir.

| Ne | Nerede |
|---|---|
| Varlık sınıfları (tablolar) | `VeterinerKlinigi/Models` |
| Veritabanı bağlamı, ilişkiler, silme davranışları, indeksler (Fluent API) | `VeterinerKlinigi/Data/ApplicationDbContext.cs` |
| Migration'lar (şema geçmişi) | `VeterinerKlinigi/Migrations` (`IlkKurulum`, `KlinikEklendi`) |
| Bağlantı dizesi | `VeterinerKlinigi/appsettings.json` → `ConnectionStrings:DefaultConnection` (`Data Source=VeterinerKlinigi.db`; parola yoktur) |
| Veritabanı dosyası | Çalışma klasöründe `VeterinerKlinigi.db` (otomatik oluşur, `.gitignore` ile repoya girmez) |
| Örnek veri (seed) | `Data/IdentitySeed.cs` (roller, admin), `Data/DemoVeriSeed.cs` (klinik, hizmet, uzmanlık, veteriner), `Data/CalismaSaatiSeed.cs` (çalışma saatleri) |

**Nasıl çalışır:** `Program.cs` açılışta `Database.MigrateAsync()` çağırır. Veritabanı yoksa oluşturulur, bekleyen migration'lar uygulanır; ardından seed verileri yalnızca tablo boşsa eklenir (var olan veri ezilmez).

**Modeldeki temel ilişkiler**

- Klinik 1-N Hizmet, Veteriner ve CalismaSaati. Hizmet adı klinik içinde benzersizdir; klinik başına her gün için tek çalışma saati kaydı vardır.
- Veteriner N-N UzmanlikAlani ve N-N Hizmet (`VeterinerUzmanliklari`, `VeterinerHizmetleri` birleştirme tabloları); Veteriner 1-N Musaitlik.
- ApplicationUser (üye) 1-N EvcilHayvan; EvcilHayvan 1-N AsiKaydi ve 1-N Randevu.
- Randevu, EvcilHayvan + Hizmet + Veteriner'e bağlanır ve 1-1 MuayeneNotu içerir.
- Silme kuralları: Randevu geçmişi korunur (hayvan, hizmet, veteriner silinirken bağlı randevu varsa `Restrict`); müsaitlik, çalışma saati, aşı kaydı ve muayene notu bağlı olduğu kayıtla birlikte silinir (`Cascade`).
- Sorgu performansı için indeksler: `Randevu(VeterinerId, BaslangicZamani)`, `Randevu(Durum)`, `AsiKaydi(SonrakiDozTarihi)`.
- SQLite `decimal` desteklemediği için ücret ve kilo gibi alanlar `double` olarak saklanır (`ConfigureConventions`).

**Komutlar** (`dotnet tool install --global dotnet-ef` gerekir; `VeterinerKlinigi` klasöründe çalıştırın)

```
dotnet ef migrations list                      # uygulanmış / bekleyen migration'lar
dotnet ef migrations add YeniDegisiklik        # model değişince yeni migration üretir
dotnet ef database update                      # migration'ları elle uygular (uygulama açılışta zaten uygular)
```

Veritabanını sıfırlamak için uygulamayı durdurup `VeterinerKlinigi.db` dosyasını silin; sonraki açılışta yeniden oluşturulur.

## Kurulum ve Çalıştırma

1. Gereksinimler: .NET 10 SDK
2. Projeyi klonlayın: git clone https://github.com/MustafaUcar0/VeterinerKlinigi.git
3. VeterinerKlinigi klasörüne girin.
4. Çalıştırın: `dotnet run` (veritabanı açılışta migration'larla kendiliğinden oluşur; ayrı bir kurulum gerekmez)

Uygulama açılışta bekleyen migration'ları uygular; rolleri, admin hesabını ve örnek klinikleri, hizmetleri, veterinerleri ve varsayılan klinik çalışma saatlerini (hafta içi 09:00-18:00, Cumartesi 10:00-14:00, Pazar kapalı) oluşturur.

Veritabanı SQLite kullanır; bağlantı dizesi appsettings.json içindeki DefaultConnection değeridir (parola içermez).

## Roller

- **Admin:** hizmet ve veteriner yönetimi, tüm randevuları onaylama/reddetme
- **Veteriner:** kendi randevularını onaylama, reddetme ve tamamlama
- **Üye:** kendi evcil hayvanlarını ekleme, düzenleme ve silme; hayvanının aşı ve randevu geçmişini görüntüleme; randevu alma ve iptal etme. Üyeler yalnızca kendi hayvanlarına ve randevularına erişebilir.

## İlk Kullanım

1. Varsayılan admin hesabı `g231210016@sakarya.edu.tr` / `sau` ile **Giriş** sayfasından oturum açın.
2. **Yönetim > Hizmetler** bölümünden hizmetleri ekleyin.
3. **Yönetim > Veterinerler** bölümünden veteriner ekleyin; detay sayfasında müsaitlik saatlerini tanımlayın ve giriş hesabı oluşturun.

## MCP Sunucusu

MCP uç noktası `/mcp` adresindedir (Streamable HTTP) ve Bearer token ister. Token, `POST /api/kimlik/giris` adresine `{"eposta": "...", "sifre": "..."}` gönderilerek alınır; yanıttaki `accessToken` değeri `Authorization: Bearer <token>` başlığıyla kullanılır. Araçlar MVC ile aynı servis katmanını kullanır ve yalnızca giriş yapan kullanıcının verisiyle çalışır.

| Araç | Açıklama | Veri yazar |
|---|---|---|
| `hizmetler` | Klinik hizmetleri (süre ve ücret) | Hayır |
| `hayvanlarim` | Üyenin kendi evcil hayvanları | Hayır |
| `uygun_saatler(hizmetId, tarih, veterinerId?)` | Hizmet ve gün için boş randevu saatleri | Hayır |
| `randevularim` | Üyenin kendi randevuları | Hayır |
| `asi_takvimi(hayvanAdi)` | Hayvanın sonraki aşısı, geçmiş ve yaklaşan aşıları | Hayır |
| `randevu_olustur` | Üyenin kendi hayvanı için "Bekliyor" randevu oluşturur | Evet |
| `randevu_iptal` | Üyenin kendi randevusunu iptal eder | Evet |

**Yapay Zekâ Asistanı sayfası** (`/Asistan`, giriş gerekir): tarayıcıdan `/mcp` adresine JSON-RPC ile bağlanır (`initialize`, `tools/list`, `tools/call`), araçları listeler, elle çağırma konsolu sunar ve Türkçe soruları kural tabanlı olarak doğru araca yönlendirir. Örnek: "Pamuk'un bir sonraki aşısı ne zaman?" sorusu `asi_takvimi({"hayvanAdi":"Pamuk"})` aracını çağırır. Claude Desktop, VS Code ya da MCP Inspector gibi bir istemci de aynı uca Bearer token ile bağlanabilir.

## Üye Kaydı, Aşı Takvimi ve Muayene Notu

- **Üye Ol** sayfasından kayıt olan kullanıcı otomatik olarak `Uye` rolünü alır ve giriş yapmış olur.
- **Aşı Takvimi** (`/AsiKaydi`): üye kendi hayvanlarının aşı kayıtlarını ekler, düzenler, siler. Sonraki dozu geçen aşılar "Gecikmiş", 30 gün içinde gelenler "Yaklaşıyor" olarak işaretlenir. Başka bir üyenin kaydına erişim `404` döner.
- **Muayene notu**: Admin ya da ilgili veteriner, **tamamlanan** randevu için `Randevu Yönetimi` ekranından muayene notu yazar/düzenler; not üyenin randevu detayında görünür.

## REST API

JSON döner, entity yerine DTO kullanır. Giriş gerektiren uçlar çerez ya da `Authorization: Bearer <token>` ile çalışır (token için MCP bölümüne bakın). Aynı iş kuralları MVC ve MCP ile ortak `IRandevuService` üzerinden işler.

| Uç | Yetki | Açıklama | Kodlar |
|---|---|---|---|
| `GET /api/klinikler` | Herkes | Aktif klinikler | 200 |
| `GET /api/klinikler/{id}` | Herkes | Tek klinik | 200, 404 |
| `GET /api/klinikler/{id}/calisma-saatleri` | Herkes | Kliniğin çalışma saatleri | 200, 404 |
| `GET /api/hizmetler?klinikId=&ara=&minUcret=&maxUcret=&maxSure=` | Herkes | Aktif hizmetleri filtreler (LINQ) | 200, 400 |
| `GET /api/hizmetler/{id}` | Herkes | Tek hizmet | 200, 404 |
| `GET /api/veterinerler?klinikId=&ara=&hizmetId=&uzmanlik=` | Herkes | Aktif veterinerleri filtreler | 200 |
| `GET /api/veterinerler/{id}` | Herkes | Tek veteriner | 200, 404 |
| `GET /api/veterinerler/{id}/uygun-saatler?hizmetId=&tarih=` | Herkes | Boş saatler | 200, 400, 404 |
| `GET /api/randevular?durum=&baslangic=&bitis=` | Giriş yapmış | Kullanıcının görebildiği randevular | 200, 400, 401 |
| `GET /api/randevular/{id}` | Giriş yapmış | Tek randevu (yetkisizse 404) | 200, 401, 404 |
| `POST /api/randevular` | Uye | Randevu oluşturur ("Bekliyor") | 201, 400, 401, 403 |
| `POST /api/randevular/{id}/iptal` | Uye | Kendi randevusunu iptal eder | 204, 404, 409 |
| `POST /api/randevular/{id}/onayla`, `/reddet`, `/tamamla` | Admin, Veteriner | Durum geçişleri | 204, 403, 404, 409 |
| `PUT /api/randevular/{id}/muayene-notu` | Admin, Veteriner | Muayene notu yazar | 204, 400, 403, 404, 409 |
| `GET /api/asi-takvimi?gun=30` | Uye | Yaklaşan/geciken aşılar | 200, 400, 401 |

Ek uçlar:

| Uç | Yetki | Açıklama | Kodlar |
|---|---|---|---|
| `GET /api/veterinerler/uygun?hizmetId=&tarih=` | Herkes | Hizmeti veren ve o gün müsait veterinerler | 200, 400, 404 |
| `GET /api/asi-takvimi/hayvan/{hayvanAdi}` | Uye | Hayvanın aşı geçmişi ve yaklaşan aşıları | 200, 401, 404 |
| `PUT /api/randevular/{id}` | Uye | Bekleyen randevuyu günceller | 204, 400, 404, 409 |
| `DELETE /api/randevular/{id}` | Admin, Uye | Randevuyu siler (üye yalnızca reddedilen/iptal edileni) | 204, 403, 404, 409 |
| `GET /api/raporlar/hizmet-ciro?baslangic=&bitis=` | Admin | Hizmet türüne göre randevu sayısı ve ciro (tamamlananlar) | 200, 400, 401, 403 |

Örnek istek / yanıt:

```
GET /api/hizmetler/1
200 OK
{"id":1,"ad":"Genel Muayene","aciklama":"Genel sağlık kontrolü ve muayene.","sureDakika":30,"ucret":350}

GET /api/hizmetler/999
404 Not Found
```

## Ekran Görüntüleri

Ana sayfa:

![Ana sayfa](docs/ekran-goruntuleri/01-ana-sayfa.jpg)

Aşı takvimi (geciken aşı işaretli):

![Aşı takvimi](docs/ekran-goruntuleri/02-asi-takvimi.jpg)

Randevu oluşturma (hizmet, veteriner ve saatler REST API'den yüklenir):

![Randevu oluştur](docs/ekran-goruntuleri/03-randevu-olustur.jpg)

MCP istemcisi (Yapay Zekâ Asistanı) araç çağırırken:

![MCP asistan](docs/ekran-goruntuleri/04-mcp-asistan.jpg)

REST API örnek çıktısı (`/api/hizmetler`):

![REST API](docs/ekran-goruntuleri/05-rest-api-hizmetler.jpg)

## Notlar

- Uygulamayı `Development` ortamında çalıştırın (`dotnet run`); statik dosyalar bu ortamda sunulur.
- Veritabanı boşsa açılışta örnek hizmetler, veterinerler ve çalışma saatleri eklenir.
- Gizli bilgi repoya konmamıştır.
