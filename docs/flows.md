# Süreç Diyagramları

Bu diyagramlar projenin **gerçek** kodundan hazırlanmıştır. Her başlığın altında ilgili dosyalar belirtilmiştir.
Genel mimari için: [architecture.md](architecture.md) · Veritabanı için: [database.md](database.md)

- [1. Sipariş oluşturma süreci](#1-sipariş-oluşturma-süreci)
- [2. Sipariş durumu ve iptal](#2-sipariş-durumu-ve-iptal)
- [3. Stok güncelleme süreci](#3-stok-güncelleme-süreci)
- [4. Barkod işlem akışı](#4-barkod-işlem-akışı)
- [5. Müşteri ve yönetici kimlik doğrulama akışı](#5-müşteri-ve-yönetici-kimlik-doğrulama-akışı)

---

## 1. Sipariş oluşturma süreci

**Dosyalar:** `Controllers/CheckoutController.cs`, `Services/OrderService.cs`, `Services/StockService.cs`

Ödeme sayfası her açıldığında forma tek kullanımlık bir **idempotency key** konur. Aynı form iki kez gönderilirse (çift tıklama, sayfa yenileme) yalnızca bir sipariş oluşur.

```mermaid
sequenceDiagram
    autonumber
    actor M as Onaylı müşteri
    participant C as CheckoutController
    participant O as OrderService
    participant S as StockService
    participant DB as SQL Server
    participant E as EmailService

    M->>C: GET /odeme
    C->>C: Sepet boş mu / sorunlu satır var mı?
    C-->>M: Ödeme formu + yeni IdempotencyKey

    M->>C: POST /odeme (form + IdempotencyKey)
    alt Sepet boş (çift tıklamada ilk istek sepeti boşaltmış)
        C->>DB: Bu anahtarla sipariş var mı?
        C-->>M: Varsa onay sayfasına yönlendir
    end
    C->>O: PlaceOrderAsync(userId, cartId, data, key)
    O->>DB: Bu anahtarla sipariş var mı?
    alt Zaten var
        O-->>C: Mevcut siparişi döndür
    else Yok
        O->>DB: BEGIN TRANSACTION
        O->>DB: Sepet kalemleri + ürün, renk, kategori
        O->>O: Ürün/kategori aktif mi?<br/>Renklerin toplamı >= minimum sipariş?<br/>Her renk için stok yeterli mi?
        alt Kural ihlali
            O->>DB: ROLLBACK
            O-->>C: Hata mesajı
            C-->>M: Form + hata + yeni anahtar
        else Kurallar tamam
            O->>DB: INSERT Order + OrderItems (fiyat ve ad kopyası)<br/>+ OrderStatusHistory (Pending)
            O->>DB: OrderNumber = PL-000123
            loop Her sepet kalemi
                O->>S: ChangeAsync(ürün, renk, Siparis, -adet)
                S->>DB: Koşullu UPDATE (stok + değişim >= 0)
                alt Etkilenen satır 0 (stok bu sırada tükendi)
                    S-->>O: Başarısız
                    O->>DB: ROLLBACK (sipariş de geri alınır)
                    O-->>C: "Stok yetersiz"
                else
                    S->>DB: INSERT StockMovement
                end
            end
            O->>DB: Sepeti boşalt
            O->>DB: COMMIT
            O->>E: Müşteriye özet + havale bilgisi,<br/>yöneticiye bildirim
            O-->>C: Başarılı
            C-->>M: /siparis/PL-000123/tamamlandi
        end
    end
```

**Neden önemli?**
- Fiyat ve tutarlar **her zaman veritabanından** okunur; tarayıcıdan gelen hiçbir tutara güvenilmez.
- Kurallar transaction'dan önce kontrol edilse de, iki müşteri aynı anda sipariş verirse son kontrol `StockService`'teki koşullu `UPDATE`'tir. Stok yetmezse **siparişin tamamı** geri alınır.
- `IdempotencyKey` veritabanında **benzersiz indeks** ile korunur; iki istek aynı anda gelse bile ikincisi `DbUpdateException` alır ve mevcut sipariş döndürülür.

---

## 2. Sipariş durumu ve iptal

**Dosyalar:** `Services/OrderService.cs` (`CanTransition`, `UpdateStatusAsync`, `CancelByCustomerAsync`)

```mermaid
stateDiagram-v2
    [*] --> Pending: Sipariş oluşturuldu
    Pending --> Confirmed
    Pending --> Processing
    Pending --> Shipped
    Pending --> Cancelled: Müşteri veya yönetici
    Confirmed --> Processing
    Confirmed --> Shipped
    Confirmed --> Cancelled: Yönetici
    Processing --> Shipped
    Processing --> Cancelled: Yönetici
    Shipped --> Delivered
    Delivered --> [*]
    Cancelled --> [*]

    note right of Cancelled
        İptalde stok geri eklenir (SiparisIptal).
        Ödeme alınmışsa durum "Refunded" olur.
        İptal edilen sipariş yeniden açılamaz.
    end note
    note left of Shipped
        Kargoya verilen sipariş iptal edilemez;
        durum geriye alınamaz.
    end note
```

- Müşteri yalnızca **`Pending`** durumundaki siparişini iptal edebilir.
- Her durum değişikliği `OrderStatusHistory` tablosuna kim, ne zaman ve hangi notla değiştirdiği bilgisiyle yazılır ve müşteriye e-posta gönderilir.
- Ödeme durumu (`Awaiting` → `Paid`) sipariş durumundan bağımsız olarak yönetici tarafından işaretlenir.

---

## 3. Stok güncelleme süreci

**Dosya:** `Services/StockService.cs`

Stoğu değiştiren **her** işlem (sipariş, iptal, elle giriş/çıkış, sayım, barkod, geri alma) yalnızca `StockService` üzerinden yapılır.

```mermaid
flowchart TD
    A(["ChangeAsync (+/- adet)<br/>veya SetAsync (sayım: yeni değer)"]) --> B{"Miktar geçerli mi?<br/>0 değil, sınır içinde"}
    B -->|Hayır| X1["Başarısız"]
    B -->|Evet| T["Transaction başlat<br/>(EF yürütme stratejisi içinde)"]
    T --> C{"Renk/varyant var mı?"}
    C -->|Evet| D["ProductColors'tan mevcut stok"]
    C -->|Hayır| E["Products'tan mevcut stok"]
    D --> F["değişim = delta<br/>veya yeni değer - mevcut"]
    E --> F
    F --> G{"mevcut + değişim < 0 ?"}
    G -->|Evet| X2["Stok yetersiz → ROLLBACK"]
    G -->|Hayır| H["Koşullu UPDATE<br/>SET stok = stok + değişim<br/>WHERE stok + değişim >= 0<br/>(sayımda: AND stok = okunan değer)"]
    H --> I{"Etkilenen satır = 0 ?"}
    I -->|Evet| X3["'Stok bu sırada değişti'<br/>→ ROLLBACK"]
    I -->|Hayır| J{"Renkli ürün mü?"}
    J -->|Evet| K["Ürün toplam stoğunu da<br/>aynı değişimle güncelle"]
    J -->|Hayır| L
    K --> L["INSERT StockMovement<br/>(tür, değişim, önce, sonra, kim, sipariş)"]
    L --> M["COMMIT"]
    M --> N(["Başarılı: önce → sonra"])
```

**Neden "önce oku, sonra yaz" değil de koşullu `UPDATE`?**
İki istek aynı anda stok 5'i okuyup ikisi de 5 düşerse stok -5 olur (**race condition**). Koşullu `UPDATE` kontrolü ve yazmayı veritabanında **tek atomik adımda** yapar; ikinci istek 0 satır etkiler ve reddedilir. Ayrıca veritabanındaki `CHECK (StockQuantity >= 0)` kısıtı son savunma hattıdır.

---

## 4. Barkod işlem akışı

**Dosyalar:** `Controllers/Admin/AdminBarcodeController.cs` (`AdminScanController`), `Services/BarcodeService.cs`, `wwwroot/js/scan.js`

Yönetici, `/admin/barkod-stok` ekranında el tipi barkod okuyucu (klavye modunda) veya telefon kamerası (html5-qrcode) ile ürün okutur.

```mermaid
sequenceDiagram
    autonumber
    actor Y as Yönetici
    participant JS as scan.js<br/>(kamera / okuyucu)
    participant C as AdminScanController
    participant B as BarcodeService
    participant S as StockService

    Y->>JS: Barkod / QR okut
    JS->>C: POST /admin/barkod-stok/okut<br/>(kod, mod = giriş/çıkış, adet)
    Note over C: Rate limit: dakikada 240 istek<br/>CSRF token zorunlu
    C->>B: FindAsync(kod)
    B->>B: Arama sırası:<br/>1) QR içindeki /urun/{slug}<br/>2) Renk (varyant) barkodu<br/>3) Ürün barkodu<br/>4) Stok kodu (SKU)
    alt Bulunamadı
        C-->>JS: "Bu barkod kayıtlı değil"
    else Renkli ürün ve renk belli değil
        C-->>JS: needVariant + renk listesi
        JS->>Y: Renk seçtir
        Y->>JS: Renk seç
        JS->>C: Aynı istek + variantId
    end
    C->>S: ChangeAsync(ürün, renk, Giris/Cikis, ±adet, yönetici e-postası)
    S-->>C: önce → sonra, movementId
    C-->>JS: JSON sonuç
    JS-->>Y: "Stok güncellendi: 120 → 130"

    opt Yanlış okutma
        Y->>JS: Geri al
        JS->>C: POST /admin/barkod-stok/geri-al (movementId)
        C->>S: UndoAsync → ters hareket (Duzeltme)
        Note over S: Sipariş hareketleri<br/>buradan geri alınamaz
    end
```

### Sayım modu

```mermaid
flowchart LR
    A["Ürünleri okut<br/>(yalnızca bul)"] --> B["Ekranda sayılan<br/>adetleri topla"]
    B --> C["POST /admin/barkod-stok/sayim-kaydet<br/>(en fazla 2000 kalem)"]
    C --> D["Her kalem için<br/>StockService.SetAsync(Sayim)"]
    D --> E["Önce / sonra / fark<br/>listesi döner"]
```

### Barkod üretimi

- **Formatlar:** Code128 (varsayılan, önek + sıra no ör. `PL000123`) ve EAN-13 (kontrol hanesi hesaplanır).
- **Çıktı:** SVG barkod ve QR (`/admin/barcode/{id}.svg`, `/admin/qr/{id}.svg`), yazdırılabilir etiket sayfası (`/admin/barkod/etiket`).
- **Benzersizlik:** Ürün ve renk barkodları veritabanında filtreli benzersiz indeksle korunur.
- **Test:** Üretilen barkodlar testlerde ZXing.Net ile **geri okunarak** doğrulanır.

---

## 5. Müşteri ve yönetici kimlik doğrulama akışı

**Dosyalar:** `Program.cs`, `Services/Auth.cs`, `Controllers/AccountController.cs`, `Controllers/Admin/AdminAuthController.cs`

Tek bir giriş sayfası (`/hesap/giris`) vardır, ama müşteri ve yönetici oturumları **iki ayrı çerez şemasıyla** tutulur.

### Giriş

```mermaid
flowchart TD
    A(["POST /hesap/giris<br/>Rate limit: IP başına 5 dk'da 8 deneme"]) --> B{"E-posta bir yöneticiye ait<br/>ve şifre doğru mu?"}
    B -->|Evet| C["Admin çerezi: .Praff.Admin<br/>Path=/admin · SameSite=Strict · 8 saat"]
    C --> D(["/admin"])
    B -->|Hayır| E["Müşteriyi ara<br/>(bulunamasa da sahte özetle şifre doğrula:<br/>yanıt süresinden hesap varlığı anlaşılmasın)"]
    E --> F{"Şifre doğru mu?"}
    F -->|Hayır| G["'E-posta veya şifre hatalı'"]
    F -->|Evet| H{"Hesap aktif mi?"}
    H -->|Hayır| I["'Hesabınız pasif'"]
    H -->|Evet| J["Misafir sepetini birleştir"]
    J --> K["Müşteri çerezi: .Praff.Customer<br/>SameSite=Lax · 14 gün<br/>Claim: rol, security stamp, onay durumu"]
    K --> L{"E-posta doğrulaması<br/>gerekli ve yapılmamış mı?"}
    L -->|Evet| M(["/hesap/dogrula"])
    L -->|Hayır| N(["Geri dönüş adresi"])
```

### Her istekte yetkilendirme

```mermaid
sequenceDiagram
    autonumber
    participant B as Tarayıcı
    participant A as Authentication<br/>(çerez)
    participant V as ValidatePrincipal<br/>(Auth.cs)
    participant DB as SQL Server
    participant P as Authorization<br/>politikası
    participant C as Controller

    B->>A: İstek + çerez
    A->>V: Çerez çözüldü
    V->>DB: Kullanıcı aktif mi ve<br/>security stamp aynı mı?
    alt Hayır (şifre değişti / pasife alındı / yönetici silindi)
        V-->>B: Oturum düşürülür → giriş sayfası
    else Evet
        V->>V: Onay durumu değiştiyse claim'leri<br/>yeniden giriş gerektirmeden yenile
        V->>P: Principal
        alt /admin/* — AdminOnly
            P->>P: Admin şeması + Admin rolü
        else Ürün, sepet, ödeme — ApprovedCustomer
            P->>P: Müşteri şeması + approved=true
        else Hesabım — CustomerOnly
            P->>P: Müşteri şeması + Customer rolü
        end
        alt Yetkisiz
            P-->>B: Onaylanmamış müşteri → /hesap/onay-bekleniyor<br/>Giriş yok → /hesap/giris
        else Yetkili
            P->>C: İstek işlenir
        end
    end
```

### Kayıt, doğrulama ve onay

```mermaid
flowchart LR
    A["Kayıt formu<br/>firma, vergi no, şifre"] --> B["Users<br/>IsApproved = false"]
    B --> C["6 haneli doğrulama kodu<br/>e-postayla gönderilir<br/>(veritabanında yalnızca özeti)"]
    B --> F["Yöneticiye yeni başvuru<br/>bildirimi"]
    C --> D{"Ayarlarda doğrulama<br/>zorunlu mu?"}
    D -->|Evet| E["Kod girilmeden<br/>hesap sayfaları açılmaz"]
    D -->|Hayır| G
    E --> G["Yönetici panelinden onay"]
    F --> G
    G --> H["Müşteriye onay e-postası"]
    H --> I["Bir sonraki istekte claim yenilenir:<br/>ürünler, fiyatlar ve sepet açılır"]
```

### Güvenlik özeti

| Önlem | Nerede |
|---|---|
| Ayrı çerez şemaları; müşteri çerezi asla yönetici yetkisi taşımaz | `Program.cs`, `Auth.cs` |
| PBKDF2 (HMAC-SHA512, 100.000 iterasyon) | `Services/Helpers.cs` (`PasswordService`) |
| Security stamp ile oturum iptali | `Auth.ValidateCustomer` / `ValidateAdmin` |
| Hesap var/yok bilgisinin sızmaması (sahte özet) | `AccountController.Login` |
| Şifre sıfırlama: tek kullanımlık, 1 saat geçerli, yalnızca SHA-256 özeti saklanır | `AccountController`, `PasswordResetToken` |
| Giriş ve formlarda hız sınırı | `Program.cs` (`login`, `forms`, `scan` politikaları) |
| Tüm POST isteklerinde CSRF doğrulaması | `AutoValidateAntiforgeryTokenAttribute` |
