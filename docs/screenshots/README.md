# Ekran Görüntüleri

Bu klasör, ana `README.md` dosyasında gösterilen **gerçek** uygulama ekran görüntülerini içerir.
Temsili, düzenlenmiş veya yapay zekâ ile üretilmiş görsel eklenmez.

## Gerekli dosyalar

| Dosya | Sayfa (adres) | Giriş gerekir mi? | Görüntüde ne olmalı |
|---|---|---|---|
| `homepage.png` | `/` | Hayır | Ana görsel (hero), kategoriler, öne çıkan ürünler |
| `products.png` | `/urunler` | Onaylı müşteri | Ürün listesi, kategori filtresi |
| `product-detail.png` | `/urun/praff-atlas-deri-kemer` | Onaylı müşteri | Görseller, renk seçimi, minimum sipariş ve koli içi adet bilgisi |
| `cart.png` | `/sepet` | Onaylı müşteri | Birkaç renkte ürün, minimum sipariş uyarısı veya ara toplam |
| `admin-dashboard.png` | `/admin` | Yönetici | Satış, sipariş ve müşteri özetleri, kritik stok listesi |
| `inventory.png` | `/admin/stok` veya `/admin/stok/hareketler` | Yönetici | Renk bazında stok ya da stok hareket geçmişi |
| `barcode.png` | Yönetim paneli → Barkod & QR | Yönetici | Ürün/renk barkod listesi, barkod formatı ve etiket ayarları |
| `mobile-view.png` | Yönetim paneli → Kategoriler (telefon genişliğinde) | Yönetici | Yönetim panelinin mobil görünümü |

## Gizlilik kuralları (önemli)

Yönetim paneli ve sipariş ekranlarında **gerçek müşteri bilgileri** görünür. Bu görüntüler herkese açık bir repoda yayınlanacağı için:

- Yönetim ekranlarını tercihen **yerel bilgisayarda, örnek verilerle** alın. Uygulama ilk açılışta 4 kategori ve 5 örnek ürün oluşturur; müşteri ve siparişleri sahte bilgilerle siz ekleyebilirsiniz.
- Canlı siteden alıyorsanız şu bilgileri **bulanıklaştırın veya kapatın**: müşteri adı, firma adı, e-posta, telefon, adres, vergi / T.C. numarası, sipariş numarası, banka (IBAN) bilgisi.
- Tarayıcının adres çubuğunda veya sekmelerde kişisel bilgi görünmediğinden emin olun.

## Teknik öneriler

- **Biçim:** PNG
- **Masaüstü:** 1280–1440 piksel genişlik, tarayıcı yakınlaştırması %100
- **Mobil:** 390 × 844 (tarayıcı geliştirici araçları → cihaz görünümü → iPhone 12/13/14)
- **Boyut:** Her dosya mümkünse 500 KB altında olsun (ör. [tinypng.com](https://tinypng.com) ile sıkıştırın)
- **Dosya adları:** Yukarıdaki tablodaki adlarla birebir aynı olmalı (küçük harf, İngilizce)

## Ekledikten sonra

Ana `README.md` içindeki **Ekran Görüntüleri** bölümünde bulunan `<!--` ve `-->` satırlarını ve altındaki
"Ekran görüntüleri yakında eklenecek." satırını silin. Görseller otomatik olarak görünür.
