using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using PraffLeather.Data;
using PraffLeather.Models;
using PraffLeather.Services;

namespace PraffLeather.Tests;

/// <summary>
/// Her test için ayrı, bellek içi bir SQLite veritabanı. Gerçek SQL çalıştığı için koşullu UPDATE (ExecuteUpdate),
/// transaction ve CHECK kısıtları da test edilir. Bağlantı kapanınca veritabanı tamamen silinir.
/// Not: Üretimde SQL Server kullanılır; SQLite yalnızca testlerde, hızlı ve yan etkisiz olduğu için tercih edildi.
/// </summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection;
    public AppDbContext Db { get; }

    public TestDb()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        // Modeldeki SQL Server collation'ı SQLite'ta tanımlı değil; testler için Türkçe, harf duyarsız karşılığını ekliyoruz.
        var tr = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;
        _connection.CreateCollation(AppDbContext.TurkishCollation, (a, b) => tr.Compare(a, b, CompareOptions.IgnoreCase));
        Db = NewContext();
        Db.Database.EnsureCreated();
    }

    /// <summary>Aynı veritabanına bağlı yeni bir context (değişiklik izleyicisi boş). Sonuçları "temiz" okumak için.</summary>
    public AppDbContext NewContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    public void Dispose()
    {
        foreach (var c in _scopes) c.Dispose();
        Db.Dispose();
        _connection.Dispose();
    }

    // ---------- Örnek veri ----------

    public Category AddCategory(bool active = true)
    {
        var c = new Category { Name = "Kemer", Slug = "kemer-" + Guid.NewGuid().ToString("N")[..6], IsActive = active };
        Db.Categories.Add(c);
        Db.SaveChanges();
        return c;
    }

    /// <summary>Renksiz ürün (stok ürün üzerinde).</summary>
    public Product AddProduct(int stock = 100, decimal price = 50m, int minOrder = 1, bool active = true, Category? category = null)
    {
        category ??= AddCategory();
        var id = Guid.NewGuid().ToString("N")[..6];
        var p = new Product
        {
            CategoryId = category.Id, Name = "Ürün " + id, Slug = "urun-" + id, Sku = "SKU-" + id,
            Price = price, StockQuantity = stock, MinOrderQuantity = minOrder, IsActive = active
        };
        Db.Products.Add(p);
        Db.SaveChanges();
        return p;
    }

    /// <summary>Renkli ürün: stok renk bazında, ürün stoğu renklerin toplamı.</summary>
    public Product AddColoredProduct(int siyah, int kahve, decimal price = 80m, int minOrder = 1)
    {
        var p = AddProduct(stock: siyah + kahve, price: price, minOrder: minOrder);
        p.Colors.Add(new ProductColor { Name = "Siyah", HexCode = "#000000", StockQuantity = siyah });
        p.Colors.Add(new ProductColor { Name = "Kahve", HexCode = "#6b3e26", StockQuantity = kahve });
        Db.SaveChanges();
        return p;
    }

    public User AddUser(bool approved = true, bool active = true)
    {
        var id = Guid.NewGuid().ToString("N")[..6];
        var u = new User
        {
            FirstName = "Test", LastName = "Müşteri", Email = $"musteri-{id}@ornek.com",
            PasswordHash = "x", IsApproved = approved, IsActive = active, EmailConfirmed = true
        };
        Db.Users.Add(u);
        Db.SaveChanges();
        return u;
    }

    // ---------- Servisler ----------
    // Uygulamada her HTTP isteği kendi DbContext'ini alır (Scoped). Testlerde de her servis çağrısı
    // yeni bir context ile oluşturulur; böylece bir önceki "istekten" kalan bayat veriler sonucu etkilemez.

    private readonly List<AppDbContext> _scopes = new();

    private AppDbContext Scope()
    {
        var c = NewContext();
        _scopes.Add(c);
        return c;
    }

    public StockService Stock() => new(Scope());

    /// <summary>Verilen müşteri adına (veya misafir olarak) çalışan sepet servisi.</summary>
    public CartService Cart(User? user = null, string? guestCartToken = null)
    {
        var ctx = new DefaultHttpContext();
        if (user != null) ctx.User = AuthSchemes.CustomerPrincipal(user);
        if (guestCartToken != null) ctx.Request.Headers.Cookie = $"{CartService.CookieName}={guestCartToken}";
        return new CartService(Scope(), new HttpContextAccessor { HttpContext = ctx });
    }

    public OrderService Orders()
    {
        var db = Scope();
        var settings = new SiteSettingsService(db, new MemoryCache(new MemoryCacheOptions()));
        var email = new EmailService(db, new NoEmailSender(), settings, new HttpContextAccessor(),
            new ConfigurationBuilder().Build(), NullLogger<EmailService>.Instance);
        return new OrderService(db, new StockService(db), settings, email, NullLogger<OrderService>.Instance);
    }

    public static CheckoutData Checkout() => new()
    {
        FullName = "Test Müşteri", Email = "musteri@ornek.com", Phone = "05000000000",
        AddressLine = "Örnek Mah. Test Sok. No:1", City = "İstanbul", District = "Kadıköy"
    };

    /// <summary>Testlerde e-posta gönderilmez.</summary>
    private sealed class NoEmailSender : IEmailSender
    {
        public bool IsConfigured => false;
        public string? FromAddress => null;
        public Task<EmailSendResult> SendAsync(string to, string subject, string htmlBody, string? replyTo = null) =>
            Task.FromResult(EmailSendResult.NotConfigured);
    }
}
