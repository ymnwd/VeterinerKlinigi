# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** b241200555
- **Adı Soyadı:** Yaman Ustaoğlu
- **Ders Grubu:** _(doldurulacak)_
- **GitHub:** https://github.com/ymnwd/VeterinerKlinigi

## Proje Hakkında

Bu proje, Sakarya Üniversitesi Web Programlama dersi (2026-2027 Güz) proje ödevi kapsamında
ASP.NET Core MVC (.NET 10) ile geliştirilen bir veteriner kliniği randevu ve hasta takip sistemidir.

Sistemde:

- Klinik hizmetleri (muayene, aşı, kısırlaştırma vb.), süreleri ve ücretleri tanımlanır.
- Veteriner hekimler, uzmanlık alanları ve müsaitlik saatleri yönetilir.
- Hayvan sahipleri üye olur, evcil hayvanlarını ve aşı kayıtlarını takip eder.
- Randevular çakışma kontrolüyle alınır, "Bekliyor" durumunda oluşur ve Admin/Veteriner tarafından onaylanır.
- REST API üzerinden LINQ ile filtrelenmiş raporlar sunulur.
- Bir MCP (Model Context Protocol) sunucusu, uygulamanın işlevlerini yapay zekâ asistanlarına araç olarak açar.

## Kullanılan Teknolojiler

ASP.NET Core MVC (.NET 10), C#, Entity Framework Core (Code First, SQLite), LINQ,
ASP.NET Core Identity, ModelContextProtocol.AspNetCore, Bootstrap 5, jQuery.

## Proje Yapısı

```
VeterinerKlinigi.sln
src/VeterinerKlinigi.Web/   ASP.NET Core MVC uygulaması
```

## Çalıştırma

```bash
dotnet run --project src/VeterinerKlinigi.Web
```

_Rapor bölümleri (ER diyagramı, ekran görüntüleri, API uçları, MCP araçları) proje geliştikçe eklenecektir._
