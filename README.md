# PRAFF LEATHER

Deri ürünleri üreten bir marka için geliştirilmiş, **toptan satış (B2B) odaklı** e-ticaret ve stok yönetim platformu.
ASP.NET Core 10 MVC, Entity Framework Core 10 ve SQL Server ile yazıldı. Mağaza ve yönetim paneli aynı projede, ayrı oturum çerezleriyle çalışır.

![.NET](https://img.shields.io/badge/.NET-10-512BD4)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-5C2D91)
![EF Core](https://img.shields.io/badge/EF%20Core-10-6DB33F)
![SQL Server](https://img.shields.io/badge/SQL%20Server-CC2927)
[![.NET CI](https://github.com/turanyalman/praff-leather/actions/workflows/dotnet.yml/badge.svg)](https://github.com/turanyalman/praff-leather/actions/workflows/dotnet.yml)

## İçindekiler

- [Proje Hakkında](#proje-hakkında)
- [Canlı Site](#canlı-site)
- [Ekran Görüntüleri](#ekran-görüntüleri)
- [B2B E-Ticaret Özellikleri](#b2b-e-ticaret-özellikleri)
- [Yönetim Paneli](#yönetim-paneli)
- [Güvenlik](#güvenlik)
- [Kullanılan Teknolojiler](#kullanılan-teknolojiler)
- [Mimari](#mimari)
- [Teknik Kararlar](#teknik-kararlar)
- [Kurulum](#kurulum)
- [Testler](#testler)
- [Karşılaşılan Teknik Sorunlar ve Çözümler](#karşılaşılan-teknik-sorunlar-ve-çözümler)
- [Yapay Zekâ Kullanımı](#yapay-zekâ-kullanımı)
- [Geliştirici](#geliştirici)

## Proje Hakkında

PRAFF LEATHER, deri kemer, cüzdan, çanta ve seyahat aksesuarları üreten bir markanın bayilere ve kurumsal müşterilere toptan satış yaptığı web sitesidir.

Perakende bir mağazadan farklı olarak:

- Ürün kataloğu, fiyatlar, sepet ve sipariş yalnızca **yönetici tarafından onaylanmış** müşterilere açıktır.
- Her ürünün bir **minimum sipariş adedi** vardır; sepet ve sipariş bu kurala göre doğrulanır.
- Ödeme **havale/EFT** ile alınır; sipariş "Ödeme Bekleniyor" durumunda oluşur ve yönetici onayıyla ilerler.
- Stok **renk bazında** tutulur; her değişiklik önceki ve sonraki değerleriyle geçmişe kaydedilir.

Proje gerçek bir müşteri için geliştirildi ve canlıda çalışıyor. Geliştirme, test, yapılandırma ve paylaşımlı hostinge yayınlama süreçlerinin tamamı üzerinde çalıştım.

## Canlı Site

🔗 **[prafftoptan.com](https://prafftoptan.com)**

## Ekran Görüntüleri

| Ana sayfa | Ürünler |
|---|---|
| ![Ana sayfa](docs/screenshots/homepage.png) | ![Ürünler](docs/screenshots/products.png) |

| Ürün detayı | Sepet |
|---|---|
| ![Ürün detayı](docs/screenshots/product-detail.png) | ![Sepet](docs/screenshots/cart.png) |

| Yönetim paneli | Stok yönetimi |
|---|---|
| ![Yönetim paneli](docs/screenshots/admin-dashboard.png) | ![Stok](docs/screenshots/inventory.png) |

| Barkod & QR | Mobil görünüm (yönetim paneli – kategoriler) |
|---|---|
| ![Barkod & QR](docs/screenshots/barcode.png) | <img src="docs/screenshots/mobile-view.png" alt="Mobil görünüm" width="260"> |

*Görüntüler canlı siteden alınmıştır; müşteri adı bulanıklaştırılmıştır.*

## B2B E-Ticaret Özellikleri

### Müşteri hesabı ve erişim
- Kayıtta firma, vergi dairesi ve vergi / T.C. kimlik numarası bilgisi
- E-posta doğrulama kodu (ayarlardan açılıp kapatılabilir)
- **Yönetici onaylı hesaplar:** onaylanmamış müşteri ürünleri, fiyatları ve sepeti göremez
- Şifremi unuttum / tek kullanımlık, süreli şifre sıfırlama bağlantısı
- Hesabım: sipariş geçmişi, sipariş detayı, profil, şifre değiştirme, adres defteri (varsayılan adres)

### Katalog
- Kategori ve ürün listeleme, ürün detayında çoklu görsel
- **Renk varyantları:** her rengin kendi stoğu
- Ürün sayfasında minimum sipariş adedi ve koli içi adet bilgisi

### Sepet ve sipariş
- **Minimum sipariş kuralı:** bir ürünün tüm renklerinin toplamı minimum adedi karşılamalıdır
- Kargo ücreti ve ücretsiz kargo eşiği yalnızca sunucuda, site ayarlarından hesaplanır
- Havale/EFT ile sipariş; banka bilgileri ödeme sayfasında ve sipariş e-postasında gösterilir
- **Çift sipariş koruması:** ödeme formuna verilen tek kullanımlık anahtar (idempotency key) ile aynı formun iki kez gönderilmesi tek sipariş oluşturur
- Sipariş anında stok düşülür; stok yetmezse sipariş oluşmaz
- Sipariş satırları ürün adı, kodu, rengi ve fiyatının **anlık kopyasını** saklar; ürün sonradan değişse de sipariş geçmişi bozulmaz
- Müşteri yalnızca "Beklemede" durumundaki siparişini iptal edebilir; iptalde stok geri eklenir
- Sipariş durum geçmişi (kim, ne zaman, hangi notla değiştirdi)
- Sipariş oluşunca müşteriye özet e-postası, yöneticiye bildirim

### Site
- Yönetimden düzenlenen yasal sayfalar (KVKK, mesafeli satış sözleşmesi, SSS vb.)
- İletişim formu
- `sitemap.xml`, `robots.txt`, çerez bildirimi

## Yönetim Paneli

| Modül | Özellikler |
|---|---|
| Gösterge paneli | Aylık satış, müşteri ve sipariş özetleri, kritik stok listesi, son notlar |
| Ürünler | Ekleme/düzenleme, görsel yükleme ve sıralama, renk varyantları, minimum sipariş ve koli içi adet, aktif/pasif |
| Kategoriler | Ekleme, sıralama, aktif/pasif |
| Stok | Renk bazında stok güncelleme, hareket geçmişi (başlangıç, giriş, çıkış, sayım, sipariş, iptal, düzeltme), CSV dışa aktarma |
| Barkod ve QR | Code128 / EAN-13 barkod ve QR üretimi (SVG), eksik barkodları toplu oluşturma, yazdırılabilir etiket sayfası |
| Barkodla stok işlemleri | Telefon kamerası veya barkod okuyucu ile ürün bulma, stok girişi/çıkışı, son işlemi geri alma, sayım kaydetme |
| Siparişler | Arama, durum ve tarih aralığı filtresi, durum ve ödeme durumu güncelleme, yönetici notu, CSV dışa aktarma |
| Müşteriler | Onay, aktif/pasif, bilgi ve adres düzenleme, e-posta doğrulama, CSV dışa aktarma |
| E-posta merkezi | Müşterilere tekil veya toplu e-posta, gönderim kayıtları, SMTP test gönderimi |
| İçerik | Yasal sayfa düzenleyici (HTML temizlenerek kaydedilir) |
| Ayarlar | Site bilgileri, iletişim ve sosyal medya, kargo ücretleri, banka bilgileri, ana sayfa görseli |
| Diğer | İletişim mesajları, yönetici notları, çoklu yönetici hesabı |

## Güvenlik

- **Ayrı kimlik doğrulama şemaları:** müşteri ve yönetici için ayrı çerezler. Yönetici çerezi yalnızca `/admin` yolunda geçerli, `SameSite=Strict`, 8 saat ömürlü
- **Rol ve politika tabanlı yetkilendirme:** `AdminOnly`, `CustomerOnly` ve onaylı müşteri politikası
- **Şifre saklama:** PBKDF2 (HMAC-SHA512, 100.000 iterasyon)
- **Security stamp:** şifre değişince veya hesap pasife alınınca açık oturumlar geçersiz olur
- **CSRF:** tüm POST isteklerinde otomatik antiforgery doğrulaması
- **Hız sınırı (rate limiting):** giriş ve form gönderimlerinde IP başına sınır
- **Güvenlik başlıkları:** Content-Security-Policy, X-Frame-Options, X-Content-Type-Options, Referrer-Policy, Permissions-Policy, HSTS
- **Dosya yükleme:** uzantı + dosya imzası (magic bytes) kontrolü, boyut sınırı
- **HTML temizleme:** yönetimden girilen içerikler HtmlSanitizer ile temizlenir
- **CSV formül enjeksiyonu koruması:** dışa aktarılan hücreler Excel formülü olarak çalıştırılamaz
- **Gizli bilgiler kod deposunda tutulmaz:** ortam ayar dosyaları, anahtarlar ve yüklenen dosyalar `.gitignore` ile dışarıda bırakılır

## Kullanılan Teknolojiler

### Backend
- C#
- .NET 10
- ASP.NET Core MVC
- Entity Framework Core 10
- Microsoft SQL Server

### Kütüphaneler ve Araçlar
- Microsoft.EntityFrameworkCore.SqlServer 10.0.15
- Microsoft.EntityFrameworkCore.Design 10.0.15
- MailKit 5.0.0
- HtmlSanitizer 11.0.26
- QRCoder 1.9.0
- html5-qrcode (tarayıcıda kamera ile barkod okuma)
- dotnet-ef 10.0.15

### Test Teknolojileri
- xUnit 2.9.3
- xunit.runner.visualstudio 3.1.4
- Microsoft.NET.Test.Sdk 17.14.1
- Microsoft.EntityFrameworkCore.Sqlite 10.0.15 (servis testleri için bellek içi veritabanı)
- coverlet.collector 6.0.4
- ZXing.Net 0.16.11 (üretilen barkodların gerçekten okunabildiğini test etmek için)

### Geliştirme Araçları
- Visual Studio
- Git
- GitHub
- Claude Code

## Mimari

Proje, ASP.NET Core MVC mimarisi üzerine kurulu, **katmanlı** bir yapıdadır. Controller'lar ince tutulur; iş kuralları servis katmanındadır.

```text
Tarayıcı
   │
   ▼
Controllers (Mağaza + Admin)  ──►  ViewModels  ──►  Views (Razor)
   │
   ▼
Services (Sepet, Sipariş, Stok, Barkod, E-posta, İçerik, Ayarlar)
   │
   ▼
Data (AppDbContext, EF Core)  ──►  SQL Server
```

```text
praff-leather/
├── Controllers/          # Mağaza controller'ları
│   └── Admin/            # Yönetim paneli controller'ları
├── Data/
│   ├── AppDbContext.cs
│   ├── DbInitializer.cs  # Migration + başlangıç verisi + ilk yönetici
│   └── Migrations/
├── Models/               # Entity sınıfları
├── Services/             # İş mantığı
├── ViewModels/
├── Views/
├── wwwroot/              # CSS, JavaScript, görseller
├── deploy/               # Veritabanı kurulum SQL betiği
├── tests/
│   └── PraffLeather.Tests/
├── Program.cs
├── appsettings.json
├── appsettings.Example.json
└── PraffLeather.csproj
```

### Katmanların Görevleri

- **Controllers:** HTTP isteklerini karşılar ve uygulama akışını yönetir.
- **Models:** Uygulamanın veri modellerini tanımlar.
- **Views:** Kullanıcı arayüzünü oluşturur.
- **Data:** Veritabanı bağlamı, migration'lar ve başlangıç verisi.
- **Services:** İş mantığını barındırır; controller'lar ince tutulur.
- **ViewModels:** Görünümlere aktarılacak ve formlardan gelen verileri düzenler.
- **wwwroot:** CSS, JavaScript, görseller ve statik dosyaları barındırır.
- **tests:** Otomatik testleri barındırır.

### Öne çıkan tasarım kararları

- **Stok değişikliklerinin tek giriş noktası `StockService`'tir.** Her değişiklik bir veritabanı transaction'ı içinde, koşullu `UPDATE` ile atomik yapılır; stok hiçbir zaman negatife düşmez ve her değişiklik bir `StockMovement` kaydı oluşturur.
- **Bağlantı dayanıklılığı:** SQL Server için `EnableRetryOnFailure` açıktır; elle açılan transaction'lar EF Core'un yürütme stratejisi içinde çalıştırılır.
- **Uzun işlemler arka planda:** toplu e-posta gönderimi bir arka plan kuyruğu (`Channel` + `BackgroundService`) üzerinden yapılır; yönetici sayfası gönderim bitene kadar beklemez.
- **Açılış hatalarına dayanıklılık:** veritabanına bağlanılamazsa veya ayar dosyası bozuksa site çökmek yerine nedeni (şifreler gizlenerek) açıklayan bir sayfa gösterir.

### Veritabanı (ER diyagramı)

SQL Server'daki 20 tablonun sipariş, katalog ve stok ile ilgili çekirdeği aşağıdadır. Tüm tablolar, alanlar, kısıtlar ve silme davranışları için: [docs/database.md](docs/database.md)

```mermaid
erDiagram
    Categories ||--o{ Products : "içerir"
    Products ||--o{ ProductColors : "renk varyantları"
    Products ||--o{ ProductImages : "görseller"
    Products ||--o{ StockMovements : "stok geçmişi"
    Users ||--o{ Addresses : "adres defteri"
    Users ||--o{ Orders : "verir"
    Users |o--o{ Carts : "sepeti"
    Carts ||--o{ CartItems : "kalemler"
    Products ||--o{ CartItems : "sepette"
    Orders ||--o{ OrderItems : "kalemler"
    Orders ||--o{ OrderStatusHistories : "durum geçmişi"
    Products |o--o{ OrderItems : "silinirse NULL"

    Products {
        int Id PK
        int CategoryId FK
        string Sku UK
        string Barcode UK
        decimal Price
        int StockQuantity "CHECK >= 0"
        int MinOrderQuantity "CHECK >= 1"
    }
    ProductColors {
        int Id PK
        int ProductId FK
        string Name
        string Barcode UK
        int StockQuantity "CHECK >= 0"
    }
    Orders {
        int Id PK
        int UserId FK
        string OrderNumber UK
        string IdempotencyKey UK
        int Status
        int PaymentStatus
        decimal Total
    }
    OrderItems {
        int Id PK
        int OrderId FK
        int ProductId FK "NULL olabilir"
        string ProductName "anlık kopya"
        decimal UnitPrice "anlık kopya"
        int Quantity
    }
    StockMovements {
        int Id PK
        int ProductId FK
        int Type
        int Quantity
        int StockBefore
        int StockAfter
    }
```

Diğer tablolar: `Admins`, `ContentPages`, `EmailVerificationCodes`, `PasswordResetTokens`, `EmailLogs`, `SiteSettings`, `ContactMessages`, `Notes`.

### Sipariş akışı

Müşterinin sipariş vermesinden yöneticinin teslim etmesine kadar olan süreç. Adım adım sıra diyagramı ve durum geçiş kuralları için: [docs/flows.md](docs/flows.md)

```mermaid
flowchart TD
    A([Onaylı müşteri sepete ürün ekler]) --> B{"Renk stoğu yeterli mi?<br/>Renkler toplamı minimumu<br/>karşılıyor mu?"}
    B -->|Hayır| A
    B -->|Evet| C["Ödeme sayfası<br/>teslimat bilgileri + tek kullanımlık anahtar"]
    C --> D{"Bu anahtarla daha önce<br/>sipariş oluştu mu?"}
    D -->|Evet| E["Mevcut siparişi göster<br/>(çift sipariş oluşmaz)"]
    D -->|Hayır| F["Transaction başlar<br/>fiyat ve stok veritabanından yeniden okunur"]
    F --> G["Sipariş + kalemler kaydedilir<br/>(ürün adı ve fiyatı kopyalanır)"]
    G --> H["Koşullu UPDATE ile stok düşülür<br/>+ StockMovement kaydı"]
    H -->|Stok yetmedi| X["Transaction geri alınır<br/>sipariş oluşmaz, sepet korunur"]
    H -->|Başarılı| I["Commit · sepet boşaltılır<br/>Durum: Beklemede · Ödeme Bekleniyor"]
    I --> J["Müşteriye özet e-postası<br/>yöneticiye bildirim"]
    J --> K["Yönetici havaleyi kontrol eder<br/>ödemeyi 'Ödendi' işaretler"]
    K --> L["Onaylandı → Hazırlanıyor → Kargoya Verildi → Teslim Edildi<br/>her değişiklik durum geçmişine yazılır"]
    I -. "Müşteri yalnızca Beklemede iken<br/>yönetici kargodan önce iptal edebilir" .-> M["İptal: stok renk bazında geri eklenir<br/>ödenmişse 'İade Edildi' işaretlenir"]
```

### Diyagramlar

| Belge | İçerik |
|---|---|
| [docs/architecture.md](docs/architecture.md) | Genel uygulama mimarisi, middleware sırası, Controller → Service → Data akışı, uygulama açılışı |
| [docs/database.md](docs/database.md) | ER diyagramı, tablolar, veri bütünlüğü kuralları, silme davranışları |
| [docs/flows.md](docs/flows.md) | Sipariş oluşturma, sipariş durumları, stok güncelleme, barkod işlemleri, müşteri ve yönetici kimlik doğrulama |

## Teknik Kararlar

Projede verdiğim başlıca teknik kararlar ve nedenleri:

| Karar | Neden | Vazgeçilen alternatif |
|---|---|---|
| **ASP.NET Core MVC** (sunucu tarafında üretilen sayfalar) | Mağaza ve yönetim paneli tek projede, tek paket olarak paylaşımlı hostinge yayınlanabiliyor. Sayfalar sunucuda üretildiği için arama motorları içeriği doğrudan okuyabiliyor. Ayrı bir frontend projesi ve API sözleşmesi yönetmek gerekmiyor. | Web API + React/Angular (SPA): iki ayrı proje, iki ayrı yayın süreci; bu ölçekte gereksiz karmaşa |
| **Entity Framework Core** | Şema migration'larla sürümleniyor ve uygulama açılışında otomatik uygulanıyor. Sorgular LINQ ile tip güvenli yazılıyor ve parametreli SQL'e dönüştüğü için SQL injection riski yok. `ExecuteUpdate` ile stok gibi kritik alanlarda tek komutluk atomik güncelleme yapılabiliyor. | Dapper / elle SQL: daha hızlı ama migration, ilişki yönetimi ve değişiklik takibi elle yapılmalı |
| **SQL Server** | Barındırma firması SQL Server sunuyor; geliştirmede Visual Studio ile gelen LocalDB kullanılıyor. Türkçe collation (`Turkish_CI_AS`) ile ı/İ, ş, ğ harfleri doğru aranıp sıralanıyor. CHECK kısıtları ve filtreli benzersiz indeksler veri bütünlüğünü veritabanı seviyesinde koruyor. | SQLite: paylaşımlı hostingde eşzamanlı yazmada sınırlı; ilk sürümde kullanıldı, sonra SQL Server'a geçildi |
| **Ayrı müşteri ve yönetici çerezleri** | İki ayrı kimlik doğrulama şeması var. Yönetici çerezi yalnızca `/admin` yolunda gönderiliyor, `SameSite=Strict` ve 8 saat ömürlü; müşteri çerezi 14 gün. Bir müşteri çerezi hiçbir koşulda yönetici yetkisi taşıyamıyor. Aynı tarayıcıda iki oturum birbirini bozmadan açık kalabiliyor. | Tek çerez + rol kontrolü: yönetici oturumu müşteri sayfalarında da dolaşır, ömürler ayrı ayarlanamaz |
| **Çerez tabanlı oturum** (JWT değil) | Sayfalar sunucuda üretildiği için tarayıcı çerezi otomatik gönderiyor. `HttpOnly` çerez JavaScript ile okunamıyor. CSRF koruması ASP.NET Core'un antiforgery mekanizmasıyla sağlanıyor. Security stamp ile oturum anında iptal edilebiliyor. | JWT: API ve mobil istemciler için uygun; ama burada token'ı saklama ve iptal etme sorunu getirir |
| **Stok renk bazında + hareket kaydı** | Toptan müşteri belirli bir rengi sipariş ediyor; ürün toplamı yeterli olsa bile seçilen renk tükenmiş olabilir. Her stok değişikliği önceki ve sonraki değeriyle `StockMovements` tablosuna yazılıyor; stok farkı çıktığında geriye dönük izlenebiliyor. | Yalnızca ürün bazında tek stok alanı |
| **Koşullu UPDATE + idempotency anahtarı** | Aynı anda gelen iki sipariş stoğu negatife düşüremiyor. Ödeme formunun iki kez gönderilmesi ikinci bir sipariş oluşturmuyor. | "Önce oku, sonra yaz" yaklaşımı: eşzamanlı isteklerde yarış durumu (race condition) oluşur |
| **Havale/EFT ile manuel ödeme** | Toptan satışta müşteriler genellikle havale ile ödüyor. Sipariş "Ödeme Bekleniyor" durumunda oluşuyor, yönetici ödemeyi kontrol edip işaretliyor. Ödeme yöntemi tek yerde tanımlı; ileride sanal POS eklenebilecek şekilde ayrıldı. | Sanal POS entegrasyonu: komisyon ve sözleşme gerektirir, ilk sürüm için gerekli değildi |
| **Tek proje, katmanlı yapı** | Controllers → Services → Data ayrımı iş kurallarını tek yerde topluyor. Proje boyutu için yeterli ve anlaşılır. | Clean Architecture / çok projeli çözüm: bu ölçekte fazla soyutlama |
| **Toplu e-posta için `Channel` tabanlı arka plan kuyruğu** | Yönetici yüzlerce müşteriye e-posta gönderirken sayfa beklemiyor. .NET'in kendi `Channel` ve `BackgroundService` yapıları kullanıldı. | Hangfire: ek paket ve ek veritabanı tabloları gerektirir |
| **Testlerde bellek içi SQLite** | EF Core'un InMemory sağlayıcısı `ExecuteUpdate`, transaction ve CHECK kısıtlarını desteklemiyor; stok mantığı ise tam olarak bunlara dayanıyor. SQLite gerçek SQL çalıştırıyor ve her test kendi boş veritabanıyla başlıyor. | EF Core InMemory: hızlı ama gerçek veritabanı davranışını taklit etmiyor |

## Kurulum

### Gereksinimler

- .NET 10 SDK
- SQL Server veya SQL Server LocalDB (Visual Studio ile birlikte gelir)
- Git

### 1. Repoyu klonlayın

```bash
git clone https://github.com/turanyalman/praff-leather.git
cd praff-leather
```

### 2. Veritabanı ayarı

`appsettings.json` dosyası varsayılan olarak **LocalDB**'ye bağlanır; Windows'ta Visual Studio kuruluysa hiçbir şey değiştirmeniz gerekmez.

Farklı bir SQL Server kullanacaksanız `appsettings.Example.json` dosyasındaki örneğe bakın. Gerçek şifreleri `appsettings.json` içine değil, Git'e eklenmeyen `appsettings.Development.json` veya `appsettings.Production.json` dosyasına yazın.

Tablolar ve örnek ürünler uygulama ilk açıldığında **otomatik** oluşturulur; ayrıca migration komutu çalıştırmanız gerekmez.

### 3. İlk yönetici hesabıyla çalıştırın

Yönetici hesabı koda gömülü değildir. İlk açılışta ortam değişkenleriyle oluşturulur:

**PowerShell**
```powershell
$env:PRAFF_ADMIN_EMAIL = "admin@ornek.com"
$env:PRAFF_ADMIN_PASSWORD = "OrnekSifre2026"
dotnet run
```

**Bash**
```bash
PRAFF_ADMIN_EMAIL=admin@ornek.com PRAFF_ADMIN_PASSWORD=OrnekSifre2026 dotnet run
```

Şifre en az 10 karakter olmalı; büyük harf, küçük harf ve rakam içermelidir. Hesap oluştuktan sonra ortam değişkenlerine gerek kalmaz.

Uygulama `http://localhost:5273` adresinde açılır. Yönetim paneline aynı giriş sayfasından (`/hesap/giris`) yönetici bilgileriyle girilir.

### 4. E-posta (isteğe bağlı)

SMTP ayarları boşsa e-posta gönderilmez; doğrulama kodları ve şifre sıfırlama bağlantıları uygulama günlüğüne yazılır. Gerçek gönderim için `Smtp` bölümünü doldurun (örnek: `appsettings.Example.json`).

## Testler

```bash
dotnet test
```

Test projesi: `tests/PraffLeather.Tests` (xUnit). Şu an **98 test** bulunur ve tamamı başarılıdır.

Servis testleri (stok, sepet, sipariş, oturum) her test için ayrı bir **bellek içi SQLite** veritabanında çalışır.
Böylece koşullu UPDATE, transaction ve CHECK kısıtları gerçek SQL ile denenir; test sonunda veritabanı tamamen silinir.
Gerçek veritabanına, SMTP sunucusuna veya ağa bağlanılmaz.

Testler her push ve pull request'te **GitHub Actions** ile otomatik çalışır ([`.github/workflows/dotnet.yml`](.github/workflows/dotnet.yml)):
.NET 10 SDK kurulur, ardından `restore → build → test` adımları uygulanır. İş akışı herhangi bir yayın (deploy) yapmaz.

| Alan | Test sayısı | Neyi doğrular |
|---|---|---|
| Barkod ve QR | 26 | EAN-13 kontrol hanesi, Code128 kodlaması ve desen genişlikleri, üretilen barkodun ZXing.Net ile **geri okunabilmesi**, QR bağlantısından ürün bulma, barkod öneki ve elle girilen barkod doğrulaması |
| Stok | 12 | Stok hareket kaydı, stoğun negatife düşmemesi (uygulama + veritabanı CHECK kısıtı), renk bazlı stok ve ürün toplamı, sayım, geri alma, geçersiz miktarlar |
| Sepet | 13 | Minimum sipariş (renkler toplamı), renk seçimi ve renk stoğu, pasif ürün/kategori, başka müşterinin sepet satırına erişilememesi, misafir sepetinin birleştirilmesi |
| Sipariş | 10 | Fiyatın veritabanından alınması, stok düşümü, aynı formun iki kez gönderilmesi (idempotency), stok/minimum sonradan değiştiğinde siparişin reddedilmesi, iptalde stok iadesi ve ödeme iadesi işareti |
| Sipariş kuralları | 10 | İzin verilen ve verilmeyen sipariş durum geçişleri, müşterinin yalnızca bekleyen siparişi iptal edebilmesi |
| Yönetici yetkilendirmesi | 7 | Tüm yönetim controller'larının `AdminOnly` politikasıyla korunması, anonim erişime açık eylem olmaması, ürün/sepet/ödeme sayfalarının onaylı müşteri gerektirmesi |
| Müşteri oturumu | 6 | Şifre değişince veya hesap pasifleşince oturumun düşmesi, yönetici onayının yeniden giriş gerektirmeden uygulanması, müşteri oturumunun yönetici yetkisi taşımaması |
| Şifre | 6 | Şifre özetinin doğrulanması, her özette farklı tuz, şifre güç kuralları |
| İçerik ve güvenlik | 8 | HTML temizleme (script ve olay işleyicileri), Türkçe karakterli URL üretimi, CSV formül enjeksiyonu koruması, e-posta metni kodlaması |

### Test sonucu

```text
Başarılı!  - Başarısız: 0, Başarılı: 98, Atlanan: 0, Toplam: 98, Süre: 1 s - PraffLeather.Tests.dll (net10.0)
```

### Test kapsamı (code coverage)

`coverlet` ile ölçülen satır kapsamı. Testler, iş kurallarının bulunduğu servislere odaklanır:

| Dosya | Kapsanan satır | Oran |
|---|---|---|
| `Services/OrderService.cs` | 170 / 182 | %93 |
| `Services/StockService.cs` | 92 / 107 | %86 |
| `Services/CartService.cs` | 179 / 210 | %85 |
| `Services/Auth.cs` | 37 / 48 | %77 |
| `Services/BarcodeService.cs` | 110 / 165 | %67 |

Projenin tamamında kapsam düşüktür (%12). Bunun nedeni, toplam satır sayısının büyük kısmını controller'lar, Razor görünümleri ve otomatik üretilen migration dosyalarının oluşturmasıdır. Bunlar için henüz HTTP seviyesinde entegrasyon testi yoktur.

Kapsamı kendiniz ölçmek için:

```bash
dotnet test --collect:"XPlat Code Coverage"
```

## Karşılaşılan Teknik Sorunlar ve Çözümler

**1. Canlı sunucuda 500.30 hatası**
Proje yerelde sorunsuz çalışırken paylaşımlı hostinge yüklediğimde site açılmadı ve IIS yalnızca "500.30 – ASP.NET Core app failed to start" hatası verdi. Küçük bir tanı uygulaması yazarak sorunun barındırma firmasının uygulama havuzunun **32-bit** çalışmasından kaynaklandığını buldum; `win-x64` için derlenen paket 32-bit süreçte yüklenemiyordu. Yayın profilini **çalışma zamanı belirtmeyen (AnyCPU), framework-dependent** pakete çevirerek sorunu çözdüm. Ayrıca uygulama açılışta çökerse boş hata sayfası yerine nedeni (şifreleri gizleyerek) gösteren bir acil durum modu ekledim.

**2. Doğru şifreyle reddedilen SMTP girişi**
E-posta sunucusu doğru kullanıcı adı ve şifreye rağmen `535 Authentication failed` döndürüyordu. MailKit'in sunucunun ilan ettiği CRAM-MD5 yöntemini seçtiğini, sunucunun ise bu yöntemi düzgün desteklemediğini fark ettim. Bu yöntemleri devre dışı bırakıp `LOGIN/PLAIN` kullanmaya zorlayarak sorunu çözdüm.

**3. Toptan satış kuralları ve renk bazlı stok**
Minimum sipariş adedinin tek renk için değil **renklerin toplamı** için geçerli olması, stoğun ise her renk için ayrı tutulması gerekiyordu. Sepet, sipariş ve stok servislerini bu kurallara göre ayırdım ve her stok değişikliğini önceki/sonraki değerleriyle hareket geçmişine kaydettim.

**4. Aynı anda gelen siparişlerde stok tutarlılığı**
İki müşteri aynı anda son ürünleri sipariş ettiğinde stoğun negatife düşmemesi gerekiyordu. Stok düşümünü "önce oku, sonra yaz" yerine **koşullu `UPDATE`** ile tek adımda yaptım ve sipariş oluşturmayı transaction içine aldım; stok yetmezse tüm sipariş geri alınıyor. Ödeme formunun iki kez gönderilmesine karşı da tek kullanımlık sipariş anahtarı ekledim.

**5. Barkodla stok yönetimi**
Depoda ürün sayımını hızlandırmak için telefon kamerasıyla barkod okutarak stok girişi/çıkışı yapılabilen bir ekran geliştirdim. Ürettiğim barkodların gerçekten okunabildiğinden emin olmak için ZXing.Net ile **üretilen barkodu geri okuyan** testler yazdım.

**6. Kodu GitHub'a güvenli şekilde taşımak**
Canlı projede veritabanı bilgileri, e-posta ayarları ve şifreleme anahtarları bulunuyordu. Paylaşmadan önce projenin temiz bir kopyasını çıkardım; gizli ayar dosyalarını, yüklenen dosyaları ve anahtarları `.gitignore` ile dışarıda bıraktım ve yapılandırma için `appsettings.Example.json` şablonu hazırladım.

## Yapay Zekâ Kullanımı

Projenin geliştirme sürecinde Claude Code yapay zekâ destekli geliştirme aracı olarak kullanılmıştır.

Yapay zekâdan kod geliştirme, hata analizi, proje organizasyonu, teknik araştırma ve geliştirme süreçlerinde destek alınmıştır.

Ancak amaç yalnızca kod üretmek değil, oluşturulan kodların çalışma mantığını anlamak, incelemek, test etmek ve gerektiğinde düzenlemektir.

Yapay zekâ destekli yazılım geliştirme araçlarının modern yazılım geliştirme süreçlerine entegrasyonu da bu projenin önemli çalışma alanlarından biridir.

## Geliştirici

**Turan Yalman**

GitHub: [@turanyalman](https://github.com/turanyalman)

Bu proje, backend geliştirme, C#, .NET ve yazılım mimarisi alanlarında kendimi geliştirme sürecimin bir parçasıdır.

---

*Proje geliştirme ve iyileştirme çalışmaları devam etmektedir.*
