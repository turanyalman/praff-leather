# Veritabanı Yapısı

Bu diyagram `Models/Entities.cs` ve `Data/AppDbContext.cs` dosyalarındaki **gerçek** entity'lerden hazırlanmıştır.
Veritabanı: SQL Server. Şema, Entity Framework Core migration'ları ile oluşturulur (`Data/Migrations/`).

> Not: Projede "Customers" adında bir tablo yoktur; toptan müşteriler `Users` tablosunda tutulur.
> Yönetici hesapları ayrı bir `Admins` tablosundadır.

## ER Diyagramı (sipariş, katalog ve stok)

```mermaid
erDiagram
    Category ||--o{ Product : "içerir"
    Product ||--o{ ProductImage : "görselleri"
    Product ||--o{ ProductColor : "renkleri"
    Product ||--o{ StockMovement : "stok hareketleri"
    Product ||--o{ CartItem : "sepette"
    Product |o--o{ OrderItem : "siparişte (silinirse NULL)"

    User ||--o{ Address : "adresleri"
    User |o--o{ Order : "siparişleri"
    User |o--o{ Cart : "sepeti"
    Cart ||--o{ CartItem : "kalemleri"

    Order ||--o{ OrderItem : "kalemleri"
    Order ||--o{ OrderStatusHistory : "durum geçmişi"

    ProductColor |o..o{ StockMovement : "VariantId (FK yok)"
    Order |o..o{ StockMovement : "OrderId (FK yok)"

    Category {
        int Id PK
        string Name
        string Slug UK
        bool IsActive
        int DisplayOrder
    }
    Product {
        int Id PK
        int CategoryId FK
        string Name
        string Slug UK
        string Sku UK
        string Barcode UK "boş olabilir"
        decimal Price
        int StockQuantity "renklerin toplamı"
        int MinOrderQuantity
        int PackSize "yalnızca bilgi"
        int CriticalStockLevel
        bool IsActive
        bool IsFeatured
    }
    ProductImage {
        int Id PK
        int ProductId FK
        string Url
        int SortOrder
    }
    ProductColor {
        int Id PK
        int ProductId FK
        string Name "ürün içinde benzersiz"
        string HexCode
        string Barcode UK "boş olabilir"
        int StockQuantity
    }
    User {
        int Id PK
        string Email UK
        string FirstName
        string LastName
        string CompanyName
        string TaxOffice
        string TaxNumber
        string PasswordHash
        string SecurityStamp
        bool IsApproved
        bool IsActive
        bool EmailConfirmed
    }
    Address {
        int Id PK
        int UserId FK
        string Title
        string City
        string District
        string AddressLine
        bool IsDefault
    }
    Cart {
        int Id PK
        string Token UK
        int UserId FK "misafirde NULL"
    }
    CartItem {
        int Id PK
        int CartId FK
        int ProductId FK
        string ColorName
        int Quantity
    }
    Order {
        int Id PK
        string OrderNumber UK "PL-000123"
        int UserId FK
        int Status "OrderStatus"
        int PaymentStatus "PaymentStatus"
        string PaymentMethod
        decimal Subtotal
        decimal ShippingCost
        decimal Total
        string IdempotencyKey UK
        datetime CreatedAt
    }
    OrderItem {
        int Id PK
        int OrderId FK
        int ProductId FK "NULL olabilir"
        string ProductName "anlık kopya"
        string Sku "anlık kopya"
        string ColorName
        decimal UnitPrice
        int Quantity
        decimal LineTotal
    }
    OrderStatusHistory {
        int Id PK
        int OrderId FK
        int Status
        string ChangedBy
        string Note
        datetime CreatedAt
    }
    StockMovement {
        int Id PK
        int ProductId FK
        int VariantId "ProductColor.Id"
        string VariantName
        int Type "StockMovementType"
        int Quantity "+ giriş / - çıkış"
        int StockBefore
        int StockAfter
        int OrderId "Order.Id"
        string CreatedBy
        datetime CreatedAt
    }
```

## ER Diyagramı (kimlik doğrulama ve içerik)

```mermaid
erDiagram
    User ||--o{ PasswordResetToken : "şifre sıfırlama"
    User ||--o{ EmailVerificationCode : "e-posta doğrulama"

    User {
        int Id PK
        string Email UK
    }
    PasswordResetToken {
        int Id PK
        int UserId FK
        string TokenHash UK "SHA-256 özeti"
        datetime ExpiresAt
        datetime UsedAt
    }
    EmailVerificationCode {
        int Id PK
        int UserId FK
        string CodeHash "kodun özeti"
        datetime ExpiresAt
        int Attempts
        datetime UsedAt
    }
    Admin {
        int Id PK
        string Email UK
        string FullName
        string PasswordHash
        string SecurityStamp
    }
    ContentPage {
        int Id PK
        string Slug UK
        string Title
        string Content "temizlenmiş HTML"
        bool IsSystem
        bool ShowInFooter
    }
    SiteSetting {
        string Key PK
        string Value
    }
    EmailLog {
        int Id PK
        string ToEmail
        string Subject
        string Category
        bool Success
        int UserId "FK yok"
    }
    ContactMessage {
        int Id PK
        string FullName
        string Email
        string Subject
        bool IsRead
    }
    Note {
        int Id PK
        string Title
        string Content
        bool IsPinned
        bool IsDone
    }
```

## Tablolar

| Tablo (DbSet) | Entity | Açıklama |
|---|---|---|
| `Categories` | `Category` | Ürün kategorileri |
| `Products` | `Product` | Ürünler; renksiz ürünlerde stok burada, renkli ürünlerde renklerin toplamı |
| `ProductImages` | `ProductImage` | Ürün görselleri ve sıraları |
| `ProductColors` | `ProductColor` | Renk varyantları; renkli ürünlerde stok renk bazında tutulur |
| `Users` | `User` | Toptan müşteriler (firma, vergi bilgileri, onay durumu) |
| `Admins` | `Admin` | Yönetici hesapları |
| `Addresses` | `Address` | Müşteri adres defteri |
| `Carts` / `CartItems` | `Cart` / `CartItem` | Sepet ve sepet kalemleri |
| `Orders` | `Order` | Siparişler; teslimat ve fatura bilgileri sipariş anında kopyalanır |
| `OrderItems` | `OrderItem` | Sipariş kalemleri; ürün adı, kodu ve fiyatın anlık kopyası |
| `OrderStatusHistories` | `OrderStatusHistory` | Sipariş durum değişiklikleri |
| `StockMovements` | `StockMovement` | Her stok değişikliğinin önceki/sonraki değeriyle kaydı |
| `PasswordResetTokens` | `PasswordResetToken` | Şifre sıfırlama bağlantıları (yalnızca özet saklanır) |
| `EmailVerificationCodes` | `EmailVerificationCode` | Kayıt doğrulama kodları (yalnızca özet saklanır) |
| `EmailLogs` | `EmailLog` | Gönderilen / gönderilemeyen e-postalar |
| `ContentPages` | `ContentPage` | KVKK, sözleşme, SSS gibi yönetimden düzenlenen sayfalar |
| `SiteSettings` | `SiteSetting` | Anahtar-değer site ayarları |
| `ContactMessages` | `ContactMessage` | İletişim formu mesajları |
| `Notes` | `Note` | Yönetim paneli not defteri |

## Sabit değer listeleri (enum)

| Enum | Değerler |
|---|---|
| `OrderStatus` | `Pending`, `Confirmed`, `Processing`, `Shipped`, `Delivered`, `Cancelled` |
| `PaymentStatus` | `Awaiting`, `Paid`, `Refunded` |
| `StockMovementType` | `Baslangic`, `Giris`, `Cikis`, `Sayim`, `Siparis`, `Duzeltme`, `SiparisIptal` |

## Veri bütünlüğü kuralları

Veritabanı seviyesinde tanımlı kurallar (uygulamadaki bir hata olsa bile geçersiz veri yazılamaz):

| Kural | Tür |
|---|---|
| `Products.StockQuantity >= 0`, `ProductColors.StockQuantity >= 0` | CHECK kısıtı |
| `Products.Price >= 0`, `MinOrderQuantity >= 1`, `CriticalStockLevel >= 0` | CHECK kısıtı |
| `CartItems.Quantity > 0` | CHECK kısıtı |
| `Slug`, `Sku`, `Email`, `OrderNumber`, `IdempotencyKey`, `TokenHash` | Benzersiz indeks |
| `Products.Barcode`, `ProductColors.Barcode` | Filtreli benzersiz indeks (yalnızca dolu olanlar) |
| `(ProductId, Name)` renkler için, `(CartId, ProductId, ColorName)` sepet için | Bileşik benzersiz indeks |
| Para alanları | `decimal(18,2)` |
| Ad, firma, kategori adları | `Turkish_CI_AS` collation (Türkçe harf duyarsız arama) |

## Silme davranışları

| İlişki | Davranış | Neden |
|---|---|---|
| Kategori → Ürün | `Restrict` | İçinde ürün olan kategori silinemez |
| Müşteri → Sipariş | `Restrict` | Siparişi olan müşteri silinemez (muhasebe kaydı) |
| Ürün → Sipariş kalemi | `SetNull` | Ürün silinse de sipariş geçmişi bozulmaz |
| Sipariş → Kalemler / Durum geçmişi | `Cascade` | Sipariş ile birlikte silinir |
| Ürün → Görseller / Renkler / Stok hareketleri | `Cascade` | Ürün ile birlikte silinir |
| Müşteri → Adresler / Sepet / Doğrulama kayıtları | `Cascade` | Müşteri ile birlikte silinir |
