# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** b241200555
- **Adı Soyadı:** Yaman Ustaoğlu
- **Ders Grubu:** B
- **GitHub:** https://github.com/ymnwd/VeterinerKlinigi

## İçindekiler

1. [Proje Hakkında](#proje-hakkında)
2. [Roller ve Özellikler](#roller-ve-özellikler)
3. [Kullanılan Teknolojiler](#kullanılan-teknolojiler)
4. [Çalıştırma](#çalıştırma)
5. [Proje Yapısı ve Mimari](#proje-yapısı-ve-mimari)
6. [Veritabanı Modeli](#veritabanı-modeli)
7. [Randevu Kuralları](#randevu-kuralları)
8. [REST API](#rest-api)
9. [MCP Sunucusu](#mcp-sunucusu)
10. [Ekran Görüntüleri](#ekran-görüntüleri)

## Proje Hakkında

Bu proje, Sakarya Üniversitesi Web Programlama dersi (2026-2027 Güz) proje ödevi kapsamında
ASP.NET Core MVC (.NET 10) ile geliştirilen bir veteriner kliniği randevu ve hasta takip sistemidir.
Uygulamadaki örnek kliniğin adı **Yaman Veteriner Kliniği**'dir.

Hayvan sahipleri üye olur, evcil hayvanlarını ve aşılarını takip eder, uygun saatlere randevu alır.
Klinik tarafında randevular onaylanır, muayene notu girilir ve raporlar görüntülenir.
Aynı işlevler REST API ve MCP sunucusu ile başka programlara ve yapay zekâ asistanlarına da açılır.

## Roller ve Özellikler

| Rol | Yapabildikleri |
|---|---|
| **Ziyaretçi** | Hizmetleri, ücretleri ve çalışma saatlerini görür, üye olur |
| **Üye** | Evcil hayvan (fotoğraflı) ve aşı kaydı ekler, yaklaşan aşıları görür, randevu alır, düzenler ve iptal eder |
| **Veteriner** | Kendisine alınan randevuları onaylar veya nedenini yazarak reddeder, muayene notu girer, hayvanların geçmişini görür ve aşı kaydı ekler |
| **Admin** | Hizmet, veteriner, müsaitlik ve çalışma saatlerini yönetir, bütün randevuları yönetir, hizmet raporunu görür |

- Yeni kayıt olan herkes **Üye** rolünü alır.
- Admin bir kullanıcı hesabını veteriner kaydına bağlayınca o hesap **Veteriner** rolünü alır.
- Üye sadece kendi hayvanlarına ve randevularına ulaşır. Başkasının kaydını açmaya çalışırsa 404 döner.
- Giriş yapan herkes **Hesabım** sayfasından adını, telefonunu, e-postasını ve şifresini değiştirebilir. Aşağıdaki admin hesabının e-postası değiştirilemez.

Uygulama ilk açılışta şu admin hesabını oluşturur:

| E-posta | Şifre |
|---|---|
| `b241200555@sakarya.edu.tr` | `sau` |

## Kullanılan Teknolojiler

| Teknoloji | Kullanım yeri |
|---|---|
| ASP.NET Core MVC (.NET 10), C# | Web uygulaması |
| Entity Framework Core (Code First, Migrations) | Veritabanı işlemleri |
| SQLite | Veritabanı (`app.db`) |
| LINQ | Sorgular, filtreler ve raporlar |
| ASP.NET Core Identity | Üyelik, giriş ve roller |
| Swagger (Swashbuckle) | REST API sayfası |
| ModelContextProtocol.AspNetCore | MCP sunucusu |
| Bootstrap 5, kendi CSS dosyamız (`site.css`), jQuery | Arayüz |

## Çalıştırma

Gereken: [.NET 10 SDK](https://dotnet.microsoft.com/download)

```bash
git clone https://github.com/ymnwd/VeterinerKlinigi
cd VeterinerKlinigi
dotnet run --project src/VeterinerKlinigi.Web --launch-profile http
```

Uygulama `http://localhost:5128` adresinde açılır. Visual Studio ile `VeterinerKlinigi.slnx` dosyası açılıp F5 ile de çalıştırılabilir.

İlk açılışta veritabanı, roller, admin hesabı, örnek hizmetler ve çalışma saatleri otomatik oluşturulur.
Randevu alabilmek için önce admin hesabıyla en az bir veteriner ve müsaitlik saati eklenmelidir.

## Proje Yapısı ve Mimari

```
VeterinerKlinigi.slnx
docs/                       API örnekleri, MCP notları, ekran görüntüleri
src/VeterinerKlinigi.Web/
  Areas/Admin/              Yönetim sayfaları (sadece Admin)
  Areas/Identity/           Giriş, üye olma ve Hesabım sayfaları
  Controllers/              MVC sayfaları
  Controllers/Api/          REST API
  Mcp/                      MCP araçları
  Services/                 İş kuralları ve yetki kontrolü
  Dtos/                     API ve MCP'nin döndürdüğü veriler
  Models/                   Varlıklar ve form modelleri
  Data/                     DbContext, migration'lar, başlangıç verileri
  Views/, wwwroot/          Arayüz
```

Üyelerin kullandığı sayfalar, REST API ve MCP **aynı servis katmanını** kullanır.
Böylece randevu çakışması ve sahiplik gibi kurallar tek yerde yazılır ve her yerde aynı çalışır.

```mermaid
flowchart TD
    Tarayici[Tarayıcı] --> MVC[MVC Controller]
    Program[Başka programlar] --> API[REST API Controller]
    Asistan[Yapay zekâ asistanı] --> MCP[MCP araçları]
    MVC --> Servis[Servis katmanı: iş kuralları ve yetki]
    API --> Servis
    MCP --> Servis
    Servis --> EF[Entity Framework Core]
    EF --> DB[(SQLite)]
```

## Veritabanı Modeli

Veritabanı Code First yaklaşımıyla oluşturulmuştur: önce C# sınıfları yazılmış, tablolar migration ile üretilmiştir.

```mermaid
erDiagram
    ApplicationUser ||--o{ EvcilHayvan : "sahibidir"
    ApplicationUser |o--o| Veteriner : "hesabıdır"
    EvcilHayvan ||--o{ AsiKaydi : "aşıları"
    EvcilHayvan ||--o{ Randevu : "randevuları"
    Hizmet ||--o{ Randevu : "için alınır"
    Veteriner ||--o{ Randevu : "bakar"
    Veteriner ||--o{ VeterinerMusaitlik : "müsaitliği"
    Veteriner }o--o{ Hizmet : "verir (VeterinerHizmetleri)"

    ApplicationUser {
        string Id PK
        string AdSoyad
        string Email
        string PasswordHash
    }
    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk "boş olabilir"
        date DogumTarihi
        decimal Kilo
        string FotografYolu "boş olabilir"
        string SahipId FK
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi "boş olabilir"
    }
    Hizmet {
        int Id PK
        string Ad
        string Aciklama "boş olabilir"
        int SureDakika
        decimal Ucret
    }
    Veteriner {
        int Id PK
        string AdSoyad
        string UzmanlikAlanlari
        string Telefon "boş olabilir"
        string KullaniciId FK "boş olabilir"
    }
    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        datetime BaslangicZamani
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu "boş olabilir"
        string RedNedeni "boş olabilir"
        datetime OlusturulmaZamani
    }
    KlinikCalismaSaati {
        int Id PK
        int Gun UK
        time Acilis
        time Kapanis
        bool KapaliMi
    }
```

| İlişki | Tür | Silme kuralı |
|---|---|---|
| Kullanıcı - Evcil hayvan | Bire çok | Kullanıcı silinirse hayvanları da silinir |
| Evcil hayvan - Aşı kaydı | Bire çok | Hayvan silinirse aşıları da silinir |
| Hayvan / Hizmet / Veteriner - Randevu | Bire çok | Randevusu olan kayıt silinemez |
| Veteriner - Müsaitlik | Bire çok | Veteriner silinirse müsaitlikleri de silinir |
| Veteriner - Hizmet | Çoka çok | Ara tablo: `VeterinerHizmetleri` |
| Kullanıcı - Veteriner | İsteğe bağlı bire bir | Hesap silinirse veteriner kaydı kalır |

- Randevunun süresi ve ücreti, alındığı anda hizmetten kopyalanır. Hizmetin ücreti sonra değişse de eski randevu bozulmaz.
- `KlinikCalismaSaati` başka tabloya bağlı değildir, haftanın her günü için bir kayıt tutar.
- Roller ve giriş bilgileri Identity'nin hazır tablolarındadır (`AspNetRoles`, `AspNetUserRoles` vb.).

## Randevu Kuralları

Randevu her zaman **Bekliyor** durumunda başlar.

```mermaid
stateDiagram-v2
    [*] --> Bekliyor
    Bekliyor --> Onaylandi : Admin veya veteriner onaylar
    Bekliyor --> Reddedildi : Admin veya veteriner reddeder
    Bekliyor --> IptalEdildi : Üye veya admin iptal eder
    Onaylandi --> IptalEdildi : Saati gelmeden iptal edilir
    Onaylandi --> Tamamlandi : Saati gelince muayene notu girilir
```

Kayıttan önce şunlar kontrol edilir. Uygun değilse nedeni kullanıcıya gösterilir:

1. Seçilen saat geçmişte mi?
2. Klinik o gün ve saatte açık mı?
3. Veteriner bu hizmeti veriyor mu ve o saatte müsait mi?
4. Hizmetin **süresi boyunca** veterinerin başka randevusu var mı?
5. Hayvanın aynı saatte başka randevusu var mı?

## REST API

Çalışan uygulamada bütün uçlar `/swagger` sayfasında denenebilir. Hazır istekler: [docs/api.http](docs/api.http)

| Metot | Adres | Açıklama | Yetki |
|---|---|---|---|
| POST | `/api/giris` | E-posta ve şifre ile token alır | Herkes |
| GET | `/api/hizmetler` | Hizmetler | Herkes |
| GET | `/api/veterinerler?uzmanlik=&hizmetId=` | Hekimler, uzmanlık ve hizmete göre filtreli | Herkes |
| GET | `/api/veterinerler/{id}` | Tek hekim | Herkes |
| GET | `/api/veterinerler/uygun?hizmetId=&tarih=` | O tarihte uygun hekimler ve boş saatleri | Herkes |
| GET | `/api/hayvanlar` | Kullanıcının görebildiği hayvanlar | Giriş gerekli |
| GET | `/api/hayvanlar/{id}` | Tek hayvan | Giriş gerekli |
| GET | `/api/hayvanlar/{id}/asilar` | Aşı geçmişi ve yaklaşan aşılar | Giriş gerekli |
| GET | `/api/randevular?durum=&veterinerId=&tarih=` | Randevular, filtreli | Giriş gerekli |
| GET | `/api/randevular/{id}` | Tek randevu | Giriş gerekli |
| POST | `/api/randevular` | Randevu alır | Giriş gerekli |
| DELETE | `/api/randevular/{id}` | Randevuyu iptal eder | Giriş gerekli |
| GET | `/api/raporlar/hizmetler?baslangic=&bitis=` | Hizmete göre randevu sayısı ve ciro | Admin |

Giriş gereken uçlar, sitenin giriş çerezini veya `Authorization: Bearer <token>` başlığını kabul eder.

### Örnek istek ve cevap

Randevu alma:

```http
POST /api/randevular
Authorization: Bearer <token>
Content-Type: application/json

{
  "evcilHayvanId": 1,
  "hizmetId": 1,
  "veterinerId": 2,
  "tarih": "2026-12-28",
  "saat": "11:00"
}
```

Cevap: `201 Created`

```json
{
  "id": 11,
  "evcilHayvan": "Pamuk",
  "hizmet": "Muayene",
  "veteriner": "Dr. Can Arslan",
  "baslangicZamani": "2026-12-28T11:00:00",
  "sureDakika": 30,
  "ucret": 750,
  "durum": "Bekliyor",
  "muayeneNotu": null,
  "redNedeni": null
}
```

Aynı veterinere 11:15 için ikinci bir randevu istenirse: `400 Bad Request`

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Saat": ["Dr. Can Arslan 11:00 - 11:30 arasında dolu. Seçilen hizmet 30 dakika sürüyor."]
  }
}
```

## MCP Sunucusu

MCP (Model Context Protocol), yapay zekâ asistanlarının bir uygulamanın işlevlerini araç olarak çağırmasını sağlar.
Sunucu `/mcp` adresindedir ve REST API ile aynı token'ı ister. Token yoksa 401 döner.

| Araç | Parametreler | Görevi |
|---|---|---|
| `uygun_saatler` | `hizmetId`, `tarih` | O gün için uygun veterinerler ve boş saatleri |
| `asi_takvimi` | `hayvanAdi`, (`hayvanId`) | Kullanıcının hayvanının yapılmış ve yaklaşan aşıları |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `baslangic`, (`hayvanId`) | "Bekliyor" durumunda randevu oluşturur, çakışma varsa nedenini döner (**veri yazar**) |
| `hizmetleri_listele` | - | Hizmetler, süreleri ve ücretleri |
| `randevularim` | - | Kullanıcının kendi randevuları |

Parantez içindeki `hayvanId` sadece aynı adda birden fazla hayvan varsa gerekir.

Örnek: `asi_takvimi` aracı `hayvanAdi = Pamuk` ile çağrılınca:

```json
{
  "hayvanId": 1,
  "hayvanAdi": "Pamuk",
  "gecmis": [
    { "asiAdi": "Karma", "yapildigiTarih": "2026-03-10" },
    { "asiAdi": "Kuduz", "yapildigiTarih": "2025-12-26" },
    { "asiAdi": "Kuduz", "yapildigiTarih": "2024-12-28" }
  ],
  "yaklasan": [
    { "asiAdi": "Kuduz", "dozTarihi": "2026-12-26", "durum": "Yaklasiyor" },
    { "asiAdi": "Karma", "dozTarihi": "2027-03-10", "durum": "Planlandi" }
  ]
}
```

Araçların bir MCP istemcisinden (MCP Inspector) çağrılması:

**asi_takvimi: Pamuk adlı hayvanın aşı takvimi**

![asi_takvimi: Pamuk adlı hayvanın aşı takvimi](docs/ekranlar/19-mcp-inspector.png)

**randevu_olustur: "Bekliyor" durumunda yeni randevu**

![randevu_olustur: "Bekliyor" durumunda yeni randevu](docs/ekranlar/20-mcp-randevu.png)

MCP Inspector, VS Code ve Claude Desktop ile bağlanma adımları: [docs/mcp.md](docs/mcp.md)

## Ekran Görüntüleri

Görüntülerdeki kişiler ve kayıtlar örnek veridir.

### Ziyaretçi

**Ana sayfa: hizmetler, ücretler ve çalışma saatleri**

![Ana sayfa: hizmetler, ücretler ve çalışma saatleri](docs/ekranlar/01-ana-sayfa.png)

**Üye olma**

![Üye olma](docs/ekranlar/02-uye-ol.png)

**Giriş**

![Giriş](docs/ekranlar/21-giris.png)

### Üye

**Üyenin ana sayfası: özet sayılar, yaklaşan randevular ve aşılar**

![Üyenin ana sayfası: özet sayılar, yaklaşan randevular ve aşılar](docs/ekranlar/03-uye-ana-sayfa.png)

**Hayvanlarım**

![Hayvanlarım](docs/ekranlar/04-hayvanlarim.png)

**Hayvan detayı: aşı ve muayene geçmişi**

![Hayvan detayı: aşı ve muayene geçmişi](docs/ekranlar/05-hayvan-detay-asilar.png)

**Yaklaşan ve geciken aşılar**

![Yaklaşan ve geciken aşılar](docs/ekranlar/06-yaklasan-asilar.png)

**Randevularım**

![Randevularım](docs/ekranlar/07-randevularim.png)

**Randevu alma: boş saatler hizmet ve tarihe göre listelenir**

![Randevu alma: boş saatler hizmet ve tarihe göre listelenir](docs/ekranlar/08-randevu-al.png)

**Çakışma kontrolü: dolu saat seçilince nedeni gösterilir**

![Çakışma kontrolü: dolu saat seçilince nedeni gösterilir](docs/ekranlar/09-cakisma-uyarisi.png)

**Hesabım: kişisel bilgiler, e-posta ve şifre tek sayfada**

![Hesabım: kişisel bilgiler, e-posta ve şifre tek sayfada](docs/ekranlar/22-hesabim.png)

### Veteriner

**Hasta randevuları: onaylama ve reddetme**

![Hasta randevuları: onaylama ve reddetme](docs/ekranlar/10-veteriner-randevulari.png)

**Onay bekleyen randevunun detayı**

![Onay bekleyen randevunun detayı](docs/ekranlar/11-randevu-onay.png)

**Muayene notu girme**

![Muayene notu girme](docs/ekranlar/12-muayene-notu.png)

### Admin

**Admin paneli**

![Admin paneli](docs/ekranlar/13-admin-panel.png)

**Hizmet yönetimi**

![Hizmet yönetimi](docs/ekranlar/14-hizmetler.png)

**Veteriner yönetimi**

![Veteriner yönetimi](docs/ekranlar/15-veterinerler.png)

**Veterinerlerin müsaitlik saatleri**

![Veterinerlerin müsaitlik saatleri](docs/ekranlar/16-musaitlik.png)

**Hizmet raporu: randevu sayısı ve ciro**

![Hizmet raporu: randevu sayısı ve ciro](docs/ekranlar/17-rapor.png)

### REST API

**Swagger sayfası**

![Swagger sayfası](docs/ekranlar/18-swagger.png)
