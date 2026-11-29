using Microsoft.EntityFrameworkCore;
using PraffLeather.Models;
using PraffLeather.Services;

namespace PraffLeather.Tests;

public class OrderServiceTests
{
    /// <summary>Müşteri sepetine ürün ekler ve sepet kimliğini döndürür.</summary>
    private static async Task<int> FillCartAsync(TestDb t, User u, params (int productId, string? color, int qty)[] lines)
    {
        var cart = t.Cart(u);
        foreach (var (productId, color, qty) in lines)
            Assert.True((await cart.AddAsync(productId, color, qty)).Success);
        return (await cart.CartIdAsync())!.Value;
    }

    [Fact]
    public async Task Order_is_created_with_db_prices_stock_is_reduced_and_cart_cleared()
    {
        using var t = new TestDb();
        var u = t.AddUser();
        var p = t.AddProduct(stock: 20, price: 12.50m);
        var cartId = await FillCartAsync(t, u, (p.Id, null, 8));

        var r = await t.Orders().PlaceOrderAsync(u.Id, cartId, TestDb.Checkout(), "key-1");

        Assert.True(r.Success, r.Message);
        using var check = t.NewContext();
        var order = await check.Orders.Include(o => o.Items).Include(o => o.StatusHistory).SingleAsync();
        Assert.Equal($"PL-{order.Id:D6}", order.OrderNumber);
        Assert.Equal((OrderStatus.Pending, PaymentStatus.Awaiting), (order.Status, order.PaymentStatus));
        Assert.Equal(100m, order.Subtotal);
        Assert.Equal(order.Subtotal + order.ShippingCost, order.Total);
        Assert.Equal(p.Name, order.Items.Single().ProductName); // ürün bilgisinin anlık kopyası
        Assert.Single(order.StatusHistory);
        Assert.Equal(12, (await check.Products.FindAsync(p.Id))!.StockQuantity);
        Assert.Equal(StockMovementType.Siparis, (await check.StockMovements.SingleAsync()).Type);
        Assert.Empty(check.CartItems);
    }

    [Fact]
    public async Task Colored_order_reduces_the_selected_colors_stock()
    {
        using var t = new TestDb();
        var u = t.AddUser();
        var p = t.AddColoredProduct(siyah: 10, kahve: 10, minOrder: 5);
        // İlk ekleme minimumu tek başına karşılamalı (5); ikinci renk toplamın üstüne eklenir.
        var cartId = await FillCartAsync(t, u, (p.Id, "Siyah", 5), (p.Id, "Kahve", 2));

        var r = await t.Orders().PlaceOrderAsync(u.Id, cartId, TestDb.Checkout(), "key-1");

        Assert.True(r.Success, r.Message);
        using var check = t.NewContext();
        var colors = await check.ProductColors.Where(c => c.ProductId == p.Id).ToDictionaryAsync(c => c.Name, c => c.StockQuantity);
        Assert.Equal(5, colors["Siyah"]);
        Assert.Equal(8, colors["Kahve"]);
        Assert.Equal(13, (await check.Products.FindAsync(p.Id))!.StockQuantity);
    }

    [Fact]
    public async Task Same_form_submitted_twice_creates_one_order()
    {
        using var t = new TestDb();
        var u = t.AddUser();
        var p = t.AddProduct(stock: 20);
        var cartId = await FillCartAsync(t, u, (p.Id, null, 5));
        var orders = t.Orders();

        var first = await orders.PlaceOrderAsync(u.Id, cartId, TestDb.Checkout(), "same-key");
        var second = await orders.PlaceOrderAsync(u.Id, cartId, TestDb.Checkout(), "same-key");

        Assert.True(second.Success);
        Assert.Equal(first.Order!.Id, second.Order!.Id);
        using var check = t.NewContext();
        Assert.Equal(1, await check.Orders.CountAsync());
        Assert.Equal(15, (await check.Products.FindAsync(p.Id))!.StockQuantity); // stok bir kez düştü
    }

    [Fact]
    public async Task Idempotency_key_of_another_customer_is_rejected()
    {
        using var t = new TestDb();
        var a = t.AddUser();
        var p = t.AddProduct(stock: 20);
        await t.Orders().PlaceOrderAsync(a.Id, await FillCartAsync(t, a, (p.Id, null, 1)), TestDb.Checkout(), "key-a");

        var b = t.AddUser();
        var r = await t.Orders().PlaceOrderAsync(b.Id, await FillCartAsync(t, b, (p.Id, null, 1)), TestDb.Checkout(), "key-a");

        Assert.False(r.Success);
        Assert.Null(r.Order);
    }

    [Fact]
    public async Task Order_fails_if_stock_dropped_after_adding_to_cart()
    {
        using var t = new TestDb();
        var u = t.AddUser();
        var p = t.AddProduct(stock: 10);
        var cartId = await FillCartAsync(t, u, (p.Id, null, 8));
        await t.Stock().ChangeAsync(p.Id, null, StockMovementType.Cikis, -5, null, "admin"); // başka satış

        var r = await t.Orders().PlaceOrderAsync(u.Id, cartId, TestDb.Checkout(), "key-1");

        Assert.False(r.Success);
        using var check = t.NewContext();
        Assert.Empty(check.Orders);
        Assert.Equal(5, (await check.Products.FindAsync(p.Id))!.StockQuantity);
        Assert.Single(check.CartItems); // sepet korunur
    }

    [Fact]
    public async Task Order_fails_if_minimum_raised_after_adding_to_cart()
    {
        using var t = new TestDb();
        var u = t.AddUser();
        var p = t.AddProduct(stock: 100, minOrder: 1);
        var cartId = await FillCartAsync(t, u, (p.Id, null, 5));
        await t.Db.Products.Where(x => x.Id == p.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.MinOrderQuantity, 10));

        var r = await t.Orders().PlaceOrderAsync(u.Id, cartId, TestDb.Checkout(), "key-1");

        Assert.False(r.Success);
        Assert.Contains("minimum", r.Message);
    }

    [Fact]
    public async Task Empty_cart_and_invalid_key_are_rejected()
    {
        using var t = new TestDb();
        var u = t.AddUser();
        var p = t.AddProduct();
        var cartId = await FillCartAsync(t, u, (p.Id, null, 1));
        var orders = t.Orders();

        Assert.False((await orders.PlaceOrderAsync(u.Id, cartId, TestDb.Checkout(), "")).Success);
        Assert.False((await orders.PlaceOrderAsync(u.Id, cartId, TestDb.Checkout(), new string('x', 41))).Success);
        await t.Cart(u).ClearAsync();
        Assert.False((await orders.PlaceOrderAsync(u.Id, cartId, TestDb.Checkout(), "key-1")).Success);
    }

    [Fact]
    public async Task Cancelling_returns_stock_and_marks_paid_order_refunded()
    {
        using var t = new TestDb();
        var u = t.AddUser();
        var p = t.AddColoredProduct(siyah: 10, kahve: 10);
        var placed = await t.Orders().PlaceOrderAsync(u.Id, await FillCartAsync(t, u, (p.Id, "Kahve", 3)), TestDb.Checkout(), "key-1");
        await t.Db.Orders.Where(o => o.Id == placed.Order!.Id).ExecuteUpdateAsync(s => s.SetProperty(o => o.PaymentStatus, PaymentStatus.Paid));
        t.Db.ChangeTracker.Clear();

        var r = await t.Orders().UpdateStatusAsync(placed.Order!.Id, OrderStatus.Cancelled, null, "admin", notifyCustomer: false);

        Assert.True(r.Success, r.Message);
        using var check = t.NewContext();
        var order = await check.Orders.SingleAsync();
        Assert.Equal((OrderStatus.Cancelled, PaymentStatus.Refunded), (order.Status, order.PaymentStatus));
        Assert.Equal(10, (await check.ProductColors.SingleAsync(c => c.ProductId == p.Id && c.Name == "Kahve")).StockQuantity);
        Assert.Contains(check.StockMovements, m => m.Type == StockMovementType.SiparisIptal && m.Quantity == 3 && m.OrderId == order.Id);
    }

    [Fact]
    public async Task Shipped_order_cannot_be_cancelled_and_stock_is_not_returned()
    {
        using var t = new TestDb();
        var u = t.AddUser();
        var p = t.AddProduct(stock: 10);
        var placed = await t.Orders().PlaceOrderAsync(u.Id, await FillCartAsync(t, u, (p.Id, null, 4)), TestDb.Checkout(), "key-1");
        var orders = t.Orders();
        Assert.True((await orders.UpdateStatusAsync(placed.Order!.Id, OrderStatus.Shipped, null, "admin", false)).Success);

        var r = await orders.UpdateStatusAsync(placed.Order.Id, OrderStatus.Cancelled, null, "admin", false);

        Assert.False(r.Success);
        using var check = t.NewContext();
        Assert.Equal(6, (await check.Products.FindAsync(p.Id))!.StockQuantity);
    }

    [Fact]
    public async Task Customer_can_cancel_only_own_pending_order()
    {
        using var t = new TestDb();
        var u = t.AddUser();
        var p = t.AddProduct(stock: 10);
        var placed = await t.Orders().PlaceOrderAsync(u.Id, await FillCartAsync(t, u, (p.Id, null, 2)), TestDb.Checkout(), "key-1");
        var number = placed.Order!.OrderNumber;

        Assert.False((await t.Orders().CancelByCustomerAsync(t.AddUser().Id, number)).Success); // başkasının siparişi
        Assert.True((await t.Orders().CancelByCustomerAsync(u.Id, number)).Success);
        Assert.False((await t.Orders().CancelByCustomerAsync(u.Id, number)).Success);          // zaten iptal

        using var check = t.NewContext();
        Assert.Equal(10, (await check.Products.FindAsync(p.Id))!.StockQuantity);
    }
}
