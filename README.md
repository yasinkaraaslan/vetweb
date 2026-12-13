# VetWeb — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

> **Proje Başlığı:** VetWeb — Veteriner Kliniği Randevu ve Hasta Takip Sistemi  
> **Öğrenci Numarası / Adı Soyadı:** `b251210355` — `Yasin Karaaslan`  
> **Ders Grubu:** `1B`  
> **GitHub Bağlantısı:** https://github.com/yasinkaraaslan/vetweb

---

## 1. Proje Hakkında

**VetWeb**, ASP.NET Core MVC (**.NET 10 LTS**) kullanılarak geliştirilmiş bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir. Uygulama; veteriner kliniklerinin çalışma saatlerini ve hizmet kataloglarını, veteriner hekimlerin uzmanlık alanları ve haftalık müsaitlik dilimlerini, hayvan sahiplerinin evcil hayvan kayıtlarını, aşı takvimlerini, muayene notlarını ve onay mekanizmalı randevu süreçlerini tek bir sistemde yönetir.

Tüm iş kuralları (müsaitlik hesaplama, hizmet süresine göre çakışma kontrolü, sahiplik/IDOR koruması ve LINQ raporlama) ortak bir **Servis Katmanı (`Services/`)** içinde toplanmıştır. Üç farklı arayüz aynı servisleri paylaşır:

1. **ASP.NET Core MVC Web Arayüzü** (Bootstrap 5, istemci ve sunucu taraflı doğrulama, jQuery/AJAX dinamik saat seçimi)
2. **REST API** (`Controllers/Api/`, DTO yanıtları, LINQ filtreleme/gruplama ve standart HTTP durum kodları)
3. **MCP (Model Context Protocol) Sunucusu** (`ModelContextProtocol.AspNetCore`, kullanıcı bazlı Bearer anahtarı ile korunan `/mcp` ucu)

### Roller ve Varsayılan Test Hesapları

Uygulama ilk açılışta `DbInitializer` ile veritabanı migration'larını uygular ve örnek klinik, hizmet, uzmanlık, hekim, evcil hayvan (`Pamuk`) ve aşı kayıtlarını otomatik oluşturur:

| Rol | E-posta | Şifre | Yetkiler |
| --- | --- | --- | --- |
| **Admin** | `b251210355@sakarya.edu.tr` | `sau` | Yönetim paneli, Klinik/Hizmet/Uzmanlık/Veteriner CRUD, tüm randevular, ciro raporları |
| **Veteriner** | `vet@vetweb.local` | `vet123` | Kendi çalışma takvimi, kendi randevularını onaylama/reddetme/tamamlama, muayene notu ve aşı kaydı |
| **Uye** | `uye@vetweb.local` | `uye123` | Kendi evcil hayvanları CRUD + fotoğraf yükleme, aşı/muayene geçmişi, randevu alma/iptal, kişisel MCP anahtarı |

### Kullanılan Teknolojiler

- **Framework & Dil:** ASP.NET Core MVC (.NET 10 LTS), C#
- **Veritabanı & ORM:** SQLite, Entity Framework Core (Code First, Migrations), LINQ
- **Kimlik ve Yetkilendirme:** ASP.NET Core Identity + özel `McpBearer` doğrulama işleyicisi
- **Yapay Zekâ / MCP:** `ModelContextProtocol.AspNetCore` (`2.4.1`)
- **Arayüz:** Bootstrap 5, HTML5, CSS3, JavaScript, jQuery & jQuery Validation
- **Test:** xUnit (`tests/VetWeb.Tests`)

---

## 2. Kurulum ve Çalıştırma

```bash
# Projeyi derle ve tüm testleri çalıştır
dotnet build VetWeb.slnx
dotnet test VetWeb.slnx

# Web uygulamasını başlat (varsayılan: http://localhost:5008)
dotnet run --project src/VetWeb
```

> Veritabanı olarak varsayılan `Data Source=vetweb.db` (SQLite) kullanılır; depoda hiçbir parola veya gizli anahtar tutulmaz.

---

## 3. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : owns
    ApplicationUser ||--o| Veterinarian : "has profile"
    ApplicationUser ||--o{ UserApiToken : "creates MCP tokens"
    Clinic ||--o{ ServiceItem : offers
    Clinic ||--o{ Veterinarian : employs
    Clinic ||--o{ Appointment : hosts
    Veterinarian ||--o{ VetAvailability : schedules
    Veterinarian ||--o{ VeterinarianSpecialty : has
    Specialty ||--o{ VeterinarianSpecialty : includes
    Veterinarian ||--o{ VeterinarianService : performs
    ServiceItem ||--o{ VeterinarianService : "performed by"
    Pet ||--o{ VaccinationRecord : receives
    Veterinarian |o--o{ VaccinationRecord : administers
    Pet ||--o{ Appointment : books
    Veterinarian ||--o{ Appointment : handles
    ServiceItem ||--o{ Appointment : "selected in"
    Appointment ||--o| ExaminationNote : produces
    Veterinarian ||--o{ ExaminationNote : writes
```

### Temel Tablolar

- **`ApplicationUser` (`AspNetUsers`)**: Identity kullanıcısı; `FullName` ve `CreatedAt` alanlarıyla genişletilmiştir.
- **`Clinic`**: Klinik adı, adres, iletişim, açılış/kapanış saatleri (`OpeningTime`, `ClosingTime`) ve çalışma günleri bit maskesi (`WorkingDays`).
- **`ServiceItem`**: Kliniğe bağlı hizmet adı, açıklama, süre (`DurationMinutes`) ve ücret (`Price`).
- **`Specialty` & `Veterinarian`**: Hekim profili (`UserId`, `ClinicId`, `LicenseNumber`), çoktan-çoğa `VeterinarianSpecialty` ve `VeterinarianService` tabloları.
- **`VetAvailability`**: Hekimin haftalık çalışma gün ve saat dilimleri.
- **`Pet` & `VaccinationRecord`**: Hayvan sahibine bağlı evcil hayvan profilleri (tür, ırk, doğum tarihi, kilo, opsiyonel fotoğraf) ve aşı kayıtları (yapıldığı tarih, sonraki doz tarihi).
- **`Appointment` & `ExaminationNote`**: Hizmet süresi ve ücret anlık görüntüsünü (`DurationMinutesSnapshot`, `PriceSnapshot`) ve onay durumunu (`Pending`, `Approved`, `Rejected`, `Completed`, `Cancelled`) saklar; tamamlanan randevuya 1-1 `ExaminationNote` eklenebilir.
- **`UserApiToken`**: MCP istemci erişimi için SHA-256 ile özetlenmiş kullanıcı erişim anahtarları.

---

## 4. REST API Uçları

Tüm API uçları entity yerine **DTO** döndürür, ortak servis katmanı üzerinden **LINQ** sorguları çalıştırır ve standart HTTP durum kodlarını (`200`, `201`, `400`, `401`, `403`, `404`) kullanır.

| Metot | Uç Nokta | Yetki | Açıklama |
| --- | --- | --- | --- |
| `GET` | `/api/vets?clinicId=&specialtyId=` | Herkese açık | LINQ ile klinik/uzmanlığa göre veteriner listesi |
| `GET` | `/api/vets/{id}` | Herkese açık | Tek veteriner detayı (`200` / `404`) |
| `GET` | `/api/vets/available?serviceId=&date=` | Herkese açık | Seçilen hizmet ve tarih için uygun hekim ve boş saatler |
| `GET` | `/api/pets/{id}/vaccinations?onlyUpcoming=` | Giriş gerekli | Evcil hayvanın aşı geçmişi / yaklaşan aşıları (sahiplik kontrollü, `403`/`404`) |
| `GET` | `/api/appointments?status=` | Giriş gerekli | Kullanıcının rolüne göre filtrelenmiş randevular |
| `GET` | `/api/appointments/{id}` | Giriş gerekli | Tek randevu detayı (sahiplik kontrollü) |
| `POST` | `/api/appointments` | `Uye` / `Admin` | Çakışma kontrollü yeni randevu oluşturur (`201` / `400` / `403`) |
| `GET` | `/api/reports/revenue-by-service?from=&to=` | `Admin` | LINQ `GroupBy` ile hizmet bazlı randevu sayısı ve ciro raporu |

### Örnek İstek ve Cevap

**İstek:**
```http
GET /api/vets/available?serviceId=1&date=2026-12-14 HTTP/1.1
Host: localhost:5008
```

**Cevap (`200 OK`):**
```json
[
  {
    "veterinarianId": 1,
    "veterinarianName": "Dr. Ayşe Yılmaz",
    "clinicId": 1,
    "clinicName": "Sakarya Merkez Veteriner Kliniği",
    "startTime": "2026-12-14T09:00:00",
    "endTime": "2026-12-14T09:30:00",
    "durationMinutes": 30,
    "price": 500.0
  }
]
```

**Örnek Rapor Cevabı (`GET /api/reports/revenue-by-service` — `200 OK`):**
```json
{
  "from": "2026-12-01",
  "to": "2026-12-31",
  "totalAppointments": 2,
  "totalCompleted": 1,
  "totalRevenue": 900.0,
  "byService": [
    {
      "serviceItemId": 1,
      "serviceName": "Genel Muayene",
      "clinicName": "Sakarya Merkez Veteriner Kliniği",
      "appointmentCount": 1,
      "completedCount": 1,
      "totalRevenue": 500.0
    }
  ]
}
```

---

## 5. Yapay Zekâ Entegrasyonu — MCP Sunucusu

Uygulama, `ModelContextProtocol.AspNetCore` paketiyle **`/mcp`** adresinde Streamable HTTP MCP sunucusu sunar.

- **Yetkilendirme:** `/mcp` ucu `McpBearer` doğrulama şemasıyla korunur. Kimliksiz istekler **`401 Unauthorized`** döner.
- **Kişisel Erişim Anahtarı:** Giriş yapmış kullanıcı **MCP Anahtarlarım** (`/McpTokens`) sayfasından kişisel anahtar (`vw_...`) oluşturabilir ve istediğinde iptal edebilir.
- **Kullanıcı Veri İzolasyonu:** Tüm araçlar `HttpContext.User` üzerinden yalnızca ilgili kullanıcının verilerine erişir ve MVC/API ile aynı `IAppointmentService`, `IVaccinationService` ve `IPetService` katmanını kullanır.

### Sunulan MCP Araçları

| Araç Adı | Tür | Parametreler | Açıklama |
| --- | --- | --- | --- |
| `uygun_saatler` | Okuma | `hizmetId`, `tarih` (`YYYY-MM-DD`), `veterinerId?` | Belirtilen hizmet ve gün için boş hekim ve saatleri listeler |
| `asi_takvimi` | Okuma | `hayvanAdi` | Kullanıcının evcil hayvanına ait geçmiş ve yaklaşan aşıları döndürür |
| `randevu_olustur` | **Yazma** | `hayvanId`, `hizmetId`, `veterinerId`, `tarihSaat`, `notlar?` | `Bekliyor` durumunda randevu oluşturur; çakışma varsa saat aralığını belirterek uyarır |
| `randevularim` | Okuma | *(yok)* | Kullanıcının evcil hayvanlarını ve mevcut randevularını listeler |

### MCP Inspector ile Test

1. Uygulamayı başlatın: `dotnet run --project src/VetWeb`
2. `uye@vetweb.local` / `uye123` ile giriş yapıp **MCP Anahtarlarım** sayfasından bir anahtar oluşturun.
3. MCP Inspector'ı çalıştırın:
   ```bash
   npx @modelcontextprotocol/inspector
   ```
4. Transport olarak **Streamable HTTP**, URL olarak `http://localhost:5008/mcp` ve Header olarak `Authorization: Bearer <anahtariniz>` ekleyin.

**Örnek `asi_takvimi` Çağrısı Cevabı:**
```json
{
  "success": true,
  "petName": "Pamuk",
  "count": 1,
  "vaccinations": [
    {
      "PetId": 1,
      "PetName": "Pamuk",
      "VaccineName": "Kuduz Aşısı",
      "administeredDate": "2026-06-07",
      "nextDueDate": "2027-06-07",
      "IsUpcoming": true,
      "VeterinarianName": "Dr. Ayşe Yılmaz",
      "Notes": "Yıllık tekrar dozu planlandı."
    }
  ]
}
```

**Örnek Çakışma Durumunda `randevu_olustur` Cevabı:**
```json
{
  "success": false,
  "error": "Seçilen saat aralığı hekimin 10:00-10:30 randevusu ile çakışmaktadır."
}
```

---

## 6. Ekran Görüntüleri

### Ana Sayfa ve Hizmet Listesi
![Ana Sayfa](docs/screenshots/01-home.png)

### Randevu Alma Ekranı (AJAX Dinamik Saat Seçimi)
![Randevu Alma](docs/screenshots/02-appointment-booking.png)

### Tamamlanan Randevu ve Veteriner Muayene Notu
![Muayene Notu](docs/screenshots/03-vet-exam-note.png)

### Admin Ciro ve Randevu Raporu (REST API)
![Admin Raporlar](docs/screenshots/04-admin-reports.png)

### Kişisel MCP Erişim Anahtarları (`/McpTokens`)
![MCP Erişim Anahtarları](docs/screenshots/05-mcp-tokens.png)

*(MCP istemcisinden — örn. Antigravity, VS Code, Claude Desktop veya MCP Inspector — yapılan araç çağrısı ekran görüntüsü eklenecektir.)*
