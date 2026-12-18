# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| Öğrenci No | Ad Soyad | Ders Grubu |
|---|---|---|
| g231210016 | Mustafa Uçar | 2-A |
| g231210093 | Beyzanur Öztürk | 2-A |

**GitHub:** https://github.com/MustafaUcar0/VeterinerKlinigi

Sakarya Üniversitesi Web Programlama dersi (2026-2027 Güz) proje ödevi.

## İçindekiler

1. [Projenin tanıtımı](#1-projenin-tanıtımı)
2. [Kullanılan teknolojiler](#2-kullanılan-teknolojiler)
3. [Kurulum ve çalıştırma](#3-kurulum-ve-çalıştırma)
4. [Roller ve yetkilendirme](#4-roller-ve-yetkilendirme)
5. [Veritabanı modeli ve ER diyagramı](#5-veritabanı-modeli-ve-er-diyagramı)
6. [Ekran görüntüleri](#6-ekran-görüntüleri)
7. [REST API](#7-rest-api)
8. [MCP sunucusu](#8-mcp-sunucusu)
9. [Doğrulama ve güvenlik](#9-doğrulama-ve-güvenlik)

## 1. Projenin tanıtımı

Uygulama, veteriner kliniklerinde randevu ve hasta takibini tek yerden yürütmek için hazırlanmış bir ASP.NET Core MVC web sitesidir. Hayvan sahipleri kendi evcil hayvanlarını ve aşı kayıtlarını tutar, uygun saatleri görerek randevu alır; veteriner hekimler kendilerine gelen randevuları onaylar ya da reddeder ve muayene notu girer; yönetici ise klinikleri, hizmetleri ve hekimleri yönetir.

**Neler yapılabiliyor?**

- **Klinikler:** Birden fazla klinik tanımlanabilir. Her kliniğin kendi çalışma saatleri (gün gün), hizmetleri ve veteriner hekimleri vardır. Örnek veride Merkez Veteriner Kliniği ve Sapanca Şube Kliniği hazır gelir.
- **Hizmetler:** Muayene, aşı, kısırlaştırma, diş temizliği, tıraş ve bakım gibi hizmetler süre (dakika) ve ücret bilgisiyle tanımlanır.
- **Veteriner hekimler:** Her hekim için birden fazla uzmanlık alanı (küçük hayvan, egzotik hayvan, cerrahi, dermatoloji vb.), verebildiği hizmetler ve haftalık müsaitlik saatleri girilir. "Ekibimiz" sayfası hekimleri kliniğe göre listeler.
- **Evcil hayvanlar:** Üye, birden fazla hayvan ekleyebilir (tür, ırk, doğum tarihi, kilo).
- **Aşı takvimi:** Her hayvan için aşı adı, uygulama tarihi ve sonraki doz tarihi tutulur. Dozu geçen aşılar "Gecikmiş", 30 gün içinde gelenler "Yaklaşıyor" olarak işaretlenir.
- **Randevu:** Üye hayvanını, hizmeti ve hekimi seçer. Sistem; kliniğin çalışma saatini, hekimin müsaitliğini ve hizmet süresini hesaba katarak çakışmayan saatleri listeler. Randevu "Bekliyor" durumunda oluşur; Admin ya da ilgili veteriner onaylar, reddeder (red nedeniyle) veya tamamlar.
- **Muayene notu:** Tamamlanan randevu için teşhis, tedavi, reçete ve ölçülen kilo girilir; üye notu kendi randevu detayında görür.
- **Yönetim paneli:** Klinik, hizmet, veteriner ve uzmanlık alanı CRUD işlemleri, kliniklerin çalışma saatleri, hizmet bazlı ciro raporu ve veritabanı kayıtlarını salt okunur gösteren bir sayfa içerir.
- **REST API ve MCP sunucusu:** Aynı iş kuralları (ortak `IRandevuService`) MVC ekranlarından, REST API'den ve MCP araçlarından kullanılır.

## 2. Kullanılan teknolojiler

| Alan | Teknoloji |
|---|---|
| Web çatısı | ASP.NET Core MVC (.NET 10), C# |
| Veri erişimi | Entity Framework Core (Code First, Migration), LINQ, SQLite |
| Kimlik ve yetki | ASP.NET Core Identity (Admin, Veteriner, Uye rolleri) |
| MCP | ModelContextProtocol.AspNetCore |
| Arayüz | Bootstrap 5, HTML5, CSS3, JavaScript, jQuery, jQuery Validation |

Proje yapısı:

```
VeterinerKlinigi/
  Areas/Admin/      Yönetim paneli (controller, view, view model)
  Controllers/      MVC denetleyicileri; Controllers/Api altında REST API
  Data/             DbContext, rol ve örnek veri (seed) sınıfları
  Mcp/              MCP araçları
  Migrations/       EF Core migration dosyaları
  Models/           Varlık sınıfları ve data annotation kuralları
  Services/         RandevuService (iş kuralları)
  Views/            Razor görünümleri
docs/ekran-goruntuleri/   Rapordaki ekran görüntüleri
```

## 3. Kurulum ve çalıştırma

1. .NET 10 SDK kurulu olmalıdır.
2. Projeyi klonlayın:
   ```
   git clone https://github.com/MustafaUcar0/VeterinerKlinigi.git
   cd VeterinerKlinigi/VeterinerKlinigi
   ```
3. Çalıştırın:
   ```
   dotnet run
   ```
   Uygulama konsolda yazan adreste açılır (örneğin `http://localhost:5080`). Ayrı bir veritabanı kurulumu gerekmez; açılışta migration'lar uygulanır ve örnek veriler eklenir.

Açılışta otomatik olarak şunlar oluşturulur: Admin, Veteriner ve Uye rolleri; yönetici hesabı; iki klinik, hizmetler, veteriner hekimler, uzmanlık alanları ve müsaitlik saatleri; varsayılan çalışma saatleri (hafta içi 09:00-18:00, Cumartesi 10:00-14:00, Pazar kapalı). Örnek veriler yalnızca tablo boşsa eklenir, mevcut veri ezilmez.

**Giriş bilgileri**

| Rol | Hesap |
|---|---|
| Admin | `g231210016@sakarya.edu.tr` / `sau` |
| Üye | "Üye Ol" sayfasından kayıt olunur; hesap otomatik olarak Uye rolünü alır. |
| Veteriner | Admin, **Yönetim > Veterinerler** bölümünde bir hekim için giriş hesabı oluşturur. |

**İlk kullanım:** Admin olarak giriş yapınca Yönetim Paneli açılır. Buradan klinik, hizmet, veteriner ve uzmanlık alanları yönetilir. Üye olarak kayıt olup hayvan ekledikten sonra "Randevu Al" ekranından randevu alınabilir.

## 4. Roller ve yetkilendirme

| Rol | Yapabilecekleri |
|---|---|
| Admin | Klinik, hizmet, veteriner, uzmanlık alanı CRUD; çalışma saatleri; tüm randevuları onaylama, reddetme, tamamlama, silme; muayene notu; raporlar; veritabanı görünümü |
| Veteriner | Yalnızca kendi randevularını görme, onaylama, reddetme, tamamlama; muayene notu girme |
| Üye | Kendi hayvanlarını ve aşı kayıtlarını yönetme; randevu alma, düzenleme, iptal etme; muayene notunu görme |

Yetki kontrolleri kullanıcı kimliği üzerinden yapılır. Bir üye adres çubuğunda `id` değiştirerek başka bir üyenin hayvanına, aşı kaydına ya da randevusuna ulaşamaz; bu denemeler `404` döner. Aynı kural REST API ve MCP araçları için de geçerlidir. Veteriner de yalnızca kendi randevuları üzerinde işlem yapabilir, Admin sayfalarına giremez.

## 5. Veritabanı modeli ve ER diyagramı

Veritabanı Entity Framework Core **Code First** yaklaşımıyla SQLite üzerinde oluşturulur. Tablolar C# sınıflarından ve migration'lardan üretilir.

| Tablo | Açıklama |
|---|---|
| ApplicationUser | Sisteme giriş yapan kullanıcı (Identity). Üye, veteriner ve admin bu sınıfla tutulur. |
| Klinik | Klinik adı, adres, telefon, e-posta. Hizmet, veteriner ve çalışma saatleri kliniğe bağlıdır. |
| CalismaSaati | Kliniğin gün gün açılış ve kapanış saati (klinik başına gün başına bir kayıt). |
| Hizmet | Bir kliniğin hizmeti; süre (dk) ve ücret bilgisiyle. |
| Veteriner | Bir kliniğe bağlı hekim; isteğe bağlı olarak bir kullanıcı hesabına bağlanır. |
| UzmanlikAlani | Uzmanlık alanları (cerrahi, dahiliye, dermatoloji vb.). |
| Musaitlik | Hekimin haftalık müsait olduğu saat aralıkları. |
| EvcilHayvan | Üyeye ait hayvan: ad, tür, ırk, cinsiyet, doğum tarihi, kilo. |
| AsiKaydi | Hayvanın aşısı: aşı adı, uygulama tarihi, sonraki doz tarihi. |
| Randevu | Hayvan, hizmet ve hekim için alınan randevu ve durumu (Bekliyor, Onaylandı, Reddedildi, Tamamlandı, İptal Edildi). |
| MuayeneNotu | Tamamlanan randevu için teşhis, tedavi, reçete ve kilo. |

**İlişkiler**

- Klinik 1-N Hizmet, Veteriner ve CalismaSaati. Randevuda seçilen hekim, hizmetin verildiği klinikte çalışmalıdır.
- Veteriner N-N UzmanlikAlani ve Veteriner N-N Hizmet (`VeterinerUzmanliklari` ve `VeterinerHizmetleri` ara tabloları). Veteriner 1-N Musaitlik.
- Üye 1-N EvcilHayvan; EvcilHayvan 1-N AsiKaydi ve 1-N Randevu.
- Randevu; hayvan, hizmet ve hekime bağlanır ve en fazla bir MuayeneNotu içerir (1-1).
- Silme kuralları: randevu geçmişi korunur (bağlı randevusu olan hayvan, hizmet ya da hekim silinemez, `Restrict`); müsaitlik, çalışma saati, aşı kaydı ve muayene notu bağlı olduğu kayıtla birlikte silinir (`Cascade`).

### ER diyagramı

Diyagram `Models` sınıflarından ve `Data/ApplicationDbContext.cs` içindeki ilişkilerden hazırlanmıştır. Identity'nin kendi tabloları (roller vb.) gösterilmemiştir.

```mermaid
erDiagram
    Klinik ||--o{ Hizmet : "sunar"
    Klinik ||--o{ Veteriner : "çalıştırır"
    Klinik ||--o{ CalismaSaati : "çalışma saati"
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

    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        string Eposta
        bool Aktif
    }
    CalismaSaati {
        int Id PK
        int KlinikId FK
        DayOfWeek Gun
        TimeOnly AcilisSaati
        TimeOnly KapanisSaati
        bool Kapali
    }
    ApplicationUser {
        string Id PK
        string Ad
        string Soyad
        string Email
        DateTime KayitTarihi
    }
    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        HayvanTuru Tur
        string Irk
        Cinsiyet Cinsiyet
        DateOnly DogumTarihi
        decimal Kilo
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateOnly UygulamaTarihi
        DateOnly SonrakiDozTarihi
    }
    Hizmet {
        int Id PK
        int KlinikId FK
        string Ad
        int SureDakika
        decimal Ucret
        bool Aktif
    }
    Veteriner {
        int Id PK
        int KlinikId FK
        string KullaniciId FK
        string Ad
        string Soyad
        string Unvan
        bool Aktif
    }
    UzmanlikAlani {
        int Id PK
        string Ad
    }
    Musaitlik {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeOnly BaslangicSaati
        TimeOnly BitisSaati
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        DateTime BaslangicZamani
        DateTime BitisZamani
        RandevuDurumu Durum
        string RedNedeni
    }
    MuayeneNotu {
        int Id PK
        int RandevuId FK
        string Teshis
        string Tedavi
        string Recete
        decimal OlculenKilo
    }
```

### Veritabanının yönetimi

| Ne | Nerede |
|---|---|
| Varlık sınıfları | `VeterinerKlinigi/Models` |
| Bağlam, ilişkiler, silme davranışları, indeksler | `VeterinerKlinigi/Data/ApplicationDbContext.cs` |
| Migration'lar | `VeterinerKlinigi/Migrations` (`IlkKurulum`, `KlinikEklendi`) |
| Bağlantı dizesi | `appsettings.json` içinde `Data Source=VeterinerKlinigi.db` (parola yoktur) |
| Veritabanı dosyası | `VeterinerKlinigi.db`; açılışta oluşur ve `.gitignore` nedeniyle repoya girmez |
| Örnek veri | `Data/IdentitySeed.cs`, `Data/DemoVeriSeed.cs`, `Data/CalismaSaatiSeed.cs` |

`Program.cs` açılışta `Database.MigrateAsync()` çalıştırır. Kullanıcılar ve diğer kayıtlar `VeterinerKlinigi.db` dosyasında kalıcı olarak saklanır. Veritabanını sıfırlamak için uygulama durdurulup bu dosya silinir.

Admin olarak giriş yapınca **Yönetim > Veritabanı** sayfasından kullanıcılar (rolleriyle birlikte) ve tüm tabloların kayıtları salt okunur görülebilir. Şifreler geri döndürülemeyecek biçimde (hash) saklandığı için gösterilmez.

Migration komutları (`dotnet tool install --global dotnet-ef` gerekir):

```
dotnet ef migrations list
dotnet ef migrations add YeniDegisiklik
dotnet ef database update
```

## 6. Ekran görüntüleri

### Genel

| Ana sayfa | Üye Ol |
|---|---|
| ![Ana sayfa](docs/ekran-goruntuleri/01-ana-sayfa.jpg) | ![Üye ol](docs/ekran-goruntuleri/06-uye-ol.jpg) |

### Üye ekranları

Evcil hayvanlar:

![Evcil hayvanlar](docs/ekran-goruntuleri/07-evcil-hayvanlar.jpg)

Aşı takvimi (gecikmiş ve yaklaşan aşılar işaretli):

![Aşı takvimi](docs/ekran-goruntuleri/02-asi-takvimi.jpg)

Randevu alma (hizmet, hekim ve saatler REST API'den yüklenir):

![Randevu oluştur](docs/ekran-goruntuleri/03-randevu-olustur.jpg)

Randevu detayı (talep "Bekliyor" durumunda oluşur):

![Randevu detayı](docs/ekran-goruntuleri/08-randevu-detay.jpg)

### Admin ve veteriner ekranları

Randevu yönetimi (onayla, reddet):

![Randevu yönetimi](docs/ekran-goruntuleri/09-randevu-yonetimi.jpg)

Muayene notu:

![Muayene notu](docs/ekran-goruntuleri/10-muayene-notu.jpg)

Yönetim paneli:

![Yönetim paneli](docs/ekran-goruntuleri/11-admin-paneli.jpg)

Klinikler ve veteriner hekimler:

![Klinikler](docs/ekran-goruntuleri/12-klinikler.jpg)

![Veteriner hekimler](docs/ekran-goruntuleri/13-veterinerler.jpg)

Veritabanı görünümü:

![Veritabanı](docs/ekran-goruntuleri/14-veritabani.jpg)

## 7. REST API

Yanıtlar JSON'dur ve veritabanı varlıkları yerine DTO döner. Filtreleme LINQ ile yapılır. Giriş gerektiren uçlar tarayıcı çerezi ya da `Authorization: Bearer <token>` başlığıyla çalışır. Token, `POST /api/kimlik/giris` adresine `{"eposta":"...","sifre":"..."}` gönderilerek alınır.

| Uç | Yetki | Açıklama | Kodlar |
|---|---|---|---|
| `GET /api/klinikler` | Herkes | Aktif klinikler | 200 |
| `GET /api/klinikler/{id}` | Herkes | Tek klinik | 200, 404 |
| `GET /api/klinikler/{id}/calisma-saatleri` | Herkes | Kliniğin çalışma saatleri | 200, 404 |
| `GET /api/hizmetler?klinikId=&ara=&minUcret=&maxUcret=&maxSure=` | Herkes | Hizmetleri filtreler | 200, 400 |
| `GET /api/hizmetler/{id}` | Herkes | Tek hizmet | 200, 404 |
| `GET /api/veterinerler?klinikId=&ara=&hizmetId=&uzmanlik=` | Herkes | Veterinerleri filtreler | 200 |
| `GET /api/veterinerler/{id}` | Herkes | Tek veteriner | 200, 404 |
| `GET /api/veterinerler/{id}/uygun-saatler?hizmetId=&tarih=` | Herkes | Hekimin boş saatleri | 200, 400, 404 |
| `GET /api/veterinerler/uygun?hizmetId=&tarih=` | Herkes | Hizmeti veren ve o gün müsait hekimler | 200, 400, 404 |
| `GET /api/randevular?durum=&baslangic=&bitis=` | Giriş yapmış | Kullanıcının görebildiği randevular | 200, 400, 401 |
| `GET /api/randevular/{id}` | Giriş yapmış | Tek randevu (yetkisizse 404) | 200, 401, 404 |
| `POST /api/randevular` | Üye | Randevu oluşturur ("Bekliyor") | 201, 400, 401, 403 |
| `PUT /api/randevular/{id}` | Üye | Bekleyen randevuyu günceller | 204, 400, 404, 409 |
| `POST /api/randevular/{id}/iptal` | Üye | Kendi randevusunu iptal eder | 204, 404, 409 |
| `DELETE /api/randevular/{id}` | Admin, Üye | Randevuyu siler (üye yalnızca reddedilen/iptal edileni) | 204, 403, 404, 409 |
| `POST /api/randevular/{id}/onayla`, `/reddet`, `/tamamla` | Admin, Veteriner | Durum geçişleri | 204, 403, 404, 409 |
| `PUT /api/randevular/{id}/muayene-notu` | Admin, Veteriner | Muayene notu yazar | 204, 400, 403, 404, 409 |
| `GET /api/asi-takvimi?gun=30` | Üye | Yaklaşan ve geciken aşılar | 200, 400, 401 |
| `GET /api/asi-takvimi/hayvan/{hayvanAdi}` | Üye | Hayvanın aşı geçmişi | 200, 401, 404 |
| `GET /api/raporlar/hizmet-ciro?baslangic=&bitis=` | Admin | Hizmete göre randevu sayısı ve ciro | 200, 400, 401, 403 |

**Örnek istek ve yanıtlar**

```
GET /api/hizmetler/1
200 OK
{"id":1,"ad":"Genel Muayene","aciklama":"Genel sağlık kontrolü ve muayene.","sureDakika":30,"ucret":350,"klinikId":1,"klinikAdi":"Merkez Veteriner Kliniği"}

GET /api/hizmetler/999
404 Not Found
{"hata":"Hizmet bulunamadı."}

GET /api/randevular/1        (giriş yapmış üye)
200 OK
{"id":1,"evcilHayvanId":1,"evcilHayvanAdi":"Pamuk","hizmetId":1,"hizmetAdi":"Genel Muayene","veterinerId":2,"veterinerAdi":"Op. Dr. Mehmet Demir","baslangic":"2026-12-23T10:00:00","bitis":"2026-12-23T10:30:00","durum":"Bekliyor","uyeNotu":"Yıllık genel kontrol","redNedeni":null}

GET /api/randevular/1        (başka bir üye)
404 Not Found
{"hata":"Randevu bulunamadı."}
```

Tarayıcıdaki görünümler:

![Hizmetler](docs/ekran-goruntuleri/05-rest-api-hizmetler.jpg)

![Randevu](docs/ekran-goruntuleri/16-rest-api-randevu.jpg)

Randevu alma formu da hizmet, hekim ve saat listelerini jQuery ile bu API'den okur.

## 8. MCP sunucusu

MCP uç noktası `/mcp` adresindedir (Streamable HTTP) ve Bearer token ister. Token, REST API bölümündeki `POST /api/kimlik/giris` ucundan alınır. Araçlar MVC ve REST API ile aynı `IRandevuService` katmanını kullanır ve yalnızca giriş yapan kullanıcının verisiyle çalışır.

| Araç | Açıklama | Veri yazar |
|---|---|---|
| `hizmetler` | Kliniklerin hizmetleri (süre ve ücret) | Hayır |
| `hayvanlarim` | Üyenin kendi evcil hayvanları | Hayır |
| `uygun_saatler(hizmetId, tarih, veterinerId?)` | Hizmet ve gün için boş randevu saatleri | Hayır |
| `randevularim` | Üyenin kendi randevuları | Hayır |
| `asi_takvimi(hayvanAdi)` | Hayvanın sonraki aşısı, geçmiş ve yaklaşan aşıları | Hayır |
| `randevu_olustur` | Üyenin kendi hayvanı için "Bekliyor" randevu oluşturur | Evet |
| `randevu_iptal` | Üyenin kendi randevusunu iptal eder | Evet |

**MCP istemcisinden çağrı:** Menüdeki **Asistan** sayfası (`/Asistan`, giriş gerekir), tarayıcıdan `/mcp` adresine JSON-RPC ile bağlanan bir MCP istemcisidir (`initialize`, `tools/list`, `tools/call`). Sohbet kutusu, sorudaki anahtar sözcüklere göre uygun aracı seçer; araç konsolu ise herhangi bir aracı JSON parametreleriyle elle çağırır. VS Code ya da MCP Inspector gibi istemciler de aynı uca Bearer token ile bağlanabilir.

"Pamuk'un bir sonraki aşısı ne zaman?" sorusu `asi_takvimi({"hayvanAdi":"Pamuk"})` aracını çağırır:

![MCP sohbet](docs/ekran-goruntuleri/04-mcp-asistan.jpg)

Araç konsolundan `randevularim` aracının çağrılması:

![MCP araç konsolu](docs/ekran-goruntuleri/15-mcp-arac-konsolu.jpg)

## 9. Doğrulama ve güvenlik

- **Doğrulama:** Sunucu tarafında data annotation, istemci tarafında jQuery Validation kullanılır. Hata mesajları Türkçedir.
- **Çakışma kontrolü:** `RandevuService`, hizmet süresi dahil olmak üzere çalışma saati, hekim müsaitliği ve mevcut randevularla çakışmayı denetler.
- **Yetkilendirme:** Controller ve API uçlarında rol kontrolü (`[Authorize(Roles=...)]`) ve sahiplik kontrolü yapılır.
- **Gizli bilgi:** Bağlantı dizesinde parola, repoda API anahtarı bulunmaz.
- **Uygulamayı `Development` ortamında çalıştırın** (`dotnet run` bunu varsayılan olarak yapar).
