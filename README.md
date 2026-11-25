# VetWeb — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

> **Öğrenci Numarası:** `[Öğrenci Numaranız]`  
> **Adı Soyadı:** `Yasin Karaaslan`  
> **Ders Grubu:** `[Ders Grubunuz]`  
> **GitHub Bağlantısı:** `https://github.com/ykaraaslan/vetweb` *(güncelleyin)*

---

## Proje Hakkında

**VetWeb**, ASP.NET Core MVC (**.NET 10 LTS**) kullanılarak geliştirilen bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir. Uygulama; veteriner kliniklerinin çalışma saatlerini ve sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanları ve müsaitlik takvimlerini, hayvan sahiplerinin evcil hayvan profillerini, aşı takvimlerini, muayene notlarını ve randevu süreçlerini uçtan uca yönetir.

Sistem aynı iş kurallarını paylaşan üç arayüz sunar:
1. **ASP.NET Core MVC Web Arayüzü** (Bootstrap 5 + jQuery Validation)
2. **REST API** (LINQ tabanlı filtreleme, DTO yanıtları ve standart HTTP durum kodları)
3. **MCP (Model Context Protocol) Sunucusu** (`ModelContextProtocol.AspNetCore` ile yetkilendirilmiş yapay zekâ asistanı araçları)

## Kullanılan Teknolojiler

- **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#
- **Veri Erişimi:** Entity Framework Core (Code First, Migrations), LINQ
- **Kimlik Doğrulama ve Yetkilendirme:** ASP.NET Core Identity (`Admin`, `Veteriner`, `Uye` rolleri)
- **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore` (MCP C# SDK)
- **Frontend:** Bootstrap 5, HTML5, CSS3, JavaScript, jQuery
- **Test:** xUnit

## Mimari Yapı

```text
vetweb/
├── VetWeb.slnx
├── src/
│   └── VetWeb/
│       ├── Controllers/       # MVC Denetleyicileri
│       ├── Controllers/Api/   # REST API Denetleyicileri (eklenecek)
│       ├── Services/          # Ortak İş Mantığı Katmanı (MVC + API + MCP)
│       ├── Data/              # EF Core DbContext, Migrations ve DbInitializer
│       ├── Models/            # Varlık (Entity) Sınıfları
│       ├── DTOs/              # API ve Servis Veri Transfer Nesneleri
│       ├── ViewModels/        # MVC Görünüm Modelleri
│       ├── Mcp/               # Yetkilendirilmiş MCP Araçları
│       └── Views/             # Razor Görünümleri
└── tests/
    └── VetWeb.Tests/          # Birim ve Entegrasyon Testleri
```

> **Not:** İş kuralları (çakışma kontrolü, müsaitlik hesaplama, yetkilendirme) tek bir servis katmanında toplanmıştır; MVC, REST API ve MCP araçları aynı servisleri kullanır.

---

## Kurulum ve Çalıştırma

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project src/VetWeb
```

---

## Veritabanı Modeli (ER Diyagramı)

*(İlerleyen adımlarda Entity Framework Core Code-First modelleri eklendikçe güncellenecektir.)*

## Ekran Görüntüleri

*(Proje tamamlandıkça eklenecektir.)*

## REST API Uçları

*(API modülü eklendikçe örnek istek/cevaplarla belgelenecektir.)*

## MCP Sunucusu ve Araçları

*(MCP entegrasyonu tamamlandıkça araç tanımları ve MCP Inspector ekran görüntüleriyle belgelenecektir.)*
