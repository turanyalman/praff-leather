# Uygulama Mimarisi

Bu belgedeki diyagramlar projenin **gerçek** kodundan (`Program.cs`, `Controllers/`, `Services/`, `Data/`) hazırlanmıştır.
Süreç diyagramları (sipariş, stok, barkod, kimlik doğrulama) için: [flows.md](flows.md) · Veritabanı için: [database.md](database.md)

## 1. Genel uygulama mimarisi

Tek bir ASP.NET Core 10 MVC uygulaması hem mağazayı hem de yönetim panelini sunar. Uygulama IIS üzerinde (in-process) çalışır ve SQL Server kullanır.

```mermaid
flowchart TB
    subgraph Istemci["İstemci"]
        Musteri["Toptan müşteri<br/>(tarayıcı)"]
        Yonetici["Yönetici<br/>(tarayıcı / telefon kamerası)"]
    end

    subgraph Sunucu["IIS + ASP.NET Core 10 MVC"]
        MW["Middleware zinciri<br/>Güvenlik başlıkları · Statik dosyalar · Routing<br/>Rate limiting · Authentication · Authorization"]
        subgraph Web["Sunum katmanı"]
            MC["Mağaza controller'ları<br/>Home · Products · Cart · Checkout · Account"]
            AC["Admin controller'ları<br/>Dashboard · Products · Inventory · Scan · Orders<br/>Customers · Email · Pages · Settings"]
            V["Razor Views + ViewModels"]
        end
        subgraph Is["İş katmanı (Services)"]
            S1["CartService · OrderService · StockService"]
            S2["BarcodeService · ImageUploadService"]
            S3["EmailService · EmailSender · ContentPageService<br/>SiteSettingsService · PasswordService"]
            BG["BackgroundJobQueue<br/>+ BackgroundJobRunner"]
        end
        subgraph Veri["Veri katmanı"]
            DB["AppDbContext<br/>(EF Core 10)"]
        end
    end

    SQL[("SQL Server")]
    SMTP["SMTP sunucusu"]
    FS["Dosya sistemi<br/>wwwroot/uploads · App_Data/keys · App_Data/logs"]

    Musteri --> MW
    Yonetici --> MW
    MW --> MC
    MW --> AC
    MC --> V
    AC --> V
    MC --> S1
    AC --> S1
    AC --> S2
    MC --> S3
    AC --> S3
    AC --> BG
    BG --> S3
    S1 --> DB
    S2 --> DB
    S3 --> DB
    DB --> SQL
    S3 -->|MailKit| SMTP
    S2 --> FS
```

### Middleware sırası (`Program.cs`)

```mermaid
flowchart LR
    A["Açılış hatası<br/>yakalayıcı"] --> B["Request<br/>Localization<br/>(tr-TR)"]
    B --> C["Exception Handler<br/>HSTS · HTTPS<br/>(yalnızca üretim)"]
    C --> D["Status Code<br/>Pages"]
    D --> E["Güvenlik<br/>başlıkları<br/>(CSP vb.)"]
    E --> F["Static<br/>Files"]
    F --> G["Routing"]
    G --> H["Rate<br/>Limiter"]
    H --> I["Authentication<br/>(2 çerez şeması)"]
    I --> J["Authorization<br/>(politikalar)"]
    J --> K["Controllers"]
```

## 2. Controller → Service → Data akışı

Controller'lar HTTP ile ilgili işleri (model doğrulama, yönlendirme, görünüm seçimi) yapar. İş kuralları servislerdedir. Servisler veritabanına yalnızca `AppDbContext` üzerinden erişir.

```mermaid
sequenceDiagram
    autonumber
    participant B as Tarayıcı
    participant MW as Middleware<br/>(Auth, CSRF, Rate limit)
    participant C as Controller
    participant VM as ViewModel
    participant S as Service
    participant DB as AppDbContext
    participant SQL as SQL Server

    B->>MW: HTTP isteği (form + antiforgery token)
    MW->>MW: Çerez doğrula, rol/politika kontrolü
    MW->>C: Yetkili istek
    C->>VM: Model binding + DataAnnotations doğrulaması
    alt Form geçersiz
        C-->>B: Aynı görünüm + hata mesajları
    else Form geçerli
        C->>S: İş metodu çağrısı (ör. PlaceOrderAsync)
        S->>DB: LINQ sorgusu / ExecuteUpdate / SaveChanges
        DB->>SQL: Parametreli SQL
        SQL-->>DB: Sonuç
        DB-->>S: Entity'ler
        S-->>C: Sonuç nesnesi (OpResult / StockResult / PlaceOrderResult)
        C-->>B: Yönlendirme (PRG) veya görünüm / JSON
    end
```

### Katmanların sorumlulukları

| Katman | Klasör | Sorumluluk | Örnek |
|---|---|---|---|
| Sunum | `Controllers/`, `Views/`, `ViewModels/` | İstek karşılama, doğrulama, görünüm | `CheckoutController`, `CheckoutForm` |
| İş | `Services/` | Kurallar, transaction, e-posta, dosya | `OrderService.PlaceOrderAsync` |
| Veri | `Data/`, `Models/` | Şema, ilişkiler, migration, başlangıç verisi | `AppDbContext`, `DbInitializer` |

### Servisler

| Servis | Yaşam süresi | Görevi |
|---|---|---|
| `CartService` | Scoped | Sepet okuma/yazma, minimum sipariş ve stok uyarıları, misafir sepetini birleştirme |
| `OrderService` | Scoped | Sipariş oluşturma, durum geçişleri, iptal ve stok iadesi |
| `StockService` | Scoped | **Tüm stok değişikliklerinin tek giriş noktası**; atomik güncelleme + hareket kaydı |
| `BarcodeService` | Scoped | Barkod/QR üretimi, okutulan koddan ürün bulma |
| `ImageUploadService` | Scoped | Güvenli görsel yükleme (uzantı + dosya imzası kontrolü) |
| `EmailService` / `EmailSender` | Scoped | E-posta şablonları, SMTP gönderimi, gönderim kaydı |
| `ContentPageService` | Scoped | Yasal sayfalar, HTML temizleme |
| `SiteSettingsService` | Scoped | Ayarlar (bellek önbellekli), kargo hesabı |
| `PasswordService` | Singleton | PBKDF2 şifre özetleme |
| `BackgroundJobQueue` | Singleton | Arka plan iş kuyruğu (`Channel`) |
| `BackgroundJobRunner` | Hosted service | Kuyruktaki işleri ayrı scope'ta çalıştırır |

## 3. Uygulama açılışı

```mermaid
flowchart TD
    A([Uygulama başlar]) --> B{"App_Data yazılabilir mi?"}
    B -->|Evet| C["Dosya günlüğü + kalıcı<br/>Data Protection anahtarları"]
    B -->|Hayır| D["Uyarı yaz, devam et"]
    C --> E["Servisleri kaydet"]
    D --> E
    E --> F["DbInitializer"]
    F --> G["Bekleyen migration'ları uygula"]
    G --> H["Varsayılan site ayarları"]
    H --> I{"Hiç ürün/kategori var mı?"}
    I -->|Hayır| J["Örnek kategori + 5 ürün<br/>+ başlangıç stok hareketleri"]
    I -->|Evet| K["Dokunma"]
    J --> L["Yasal sayfalar"]
    K --> L
    L --> M{"PRAFF_ADMIN_EMAIL ve<br/>PRAFF_ADMIN_PASSWORD var mı?"}
    M -->|Evet, yönetici yoksa| N["İlk yöneticiyi oluştur"]
    M -->|Hayır| O["Atla"]
    N --> P([İstekleri dinle])
    O --> P
    F -. "Veritabanı hatası" .-> Q["Her isteğe 503 + nedeni<br/>(şifreler gizlenir)"]
```
