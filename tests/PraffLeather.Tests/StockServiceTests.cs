using Microsoft.EntityFrameworkCore;
using PraffLeather.Models;

namespace PraffLeather.Tests;

public class StockServiceTests
{
    [Fact]
    public async Task Change_updates_stock_and_writes_movement()
    {
        using var t = new TestDb();
        var p = t.AddProduct(stock: 10);

        var r = await t.Stock().ChangeAsync(p.Id, null, StockMovementType.Cikis, -4, "test", "admin");

        Assert.True(r.Success);
        Assert.Equal((10, 6), (r.Before, r.After));
        using var check = t.NewContext();
        Assert.Equal(6, (await check.Products.FindAsync(p.Id))!.StockQuantity);
        var m = await check.StockMovements.SingleAsync();
        Assert.Equal((StockMovementType.Cikis, -4, 10, 6), (m.Type, m.Quantity, m.StockBefore, m.StockAfter));
    }

    [Fact]
    public async Task Stock_never_goes_below_zero()
    {
        using var t = new TestDb();
        var p = t.AddProduct(stock: 3);

        var r = await t.Stock().ChangeAsync(p.Id, null, StockMovementType.Cikis, -5, null, "admin");

        Assert.False(r.Success);
        using var check = t.NewContext();
        Assert.Equal(3, (await check.Products.FindAsync(p.Id))!.StockQuantity);
        Assert.Empty(check.StockMovements);
    }

    [Fact]
    public async Task Database_check_constraint_blocks_negative_stock()
    {
        // Uygulamadaki kontroller atlansa bile veritabanı negatif stoğu kabul etmez (son savunma hattı).
        using var t = new TestDb();
        var p = t.AddProduct(stock: 1);
        await Assert.ThrowsAnyAsync<Exception>(() =>
            t.Db.Products.Where(x => x.Id == p.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.StockQuantity, -1)));
    }

    [Fact]
    public async Task Color_change_updates_color_and_product_total()
    {
        using var t = new TestDb();
        var p = t.AddColoredProduct(siyah: 10, kahve: 5);
        var siyah = p.Colors.Single(c => c.Name == "Siyah");

        var r = await t.Stock().ChangeAsync(p.Id, siyah.Id, StockMovementType.Giris, 7, null, "admin");

        Assert.True(r.Success);
        using var check = t.NewContext();
        Assert.Equal(17, (await check.ProductColors.FindAsync(siyah.Id))!.StockQuantity);
        Assert.Equal(22, (await check.Products.FindAsync(p.Id))!.StockQuantity);
        Assert.Equal("Siyah", (await check.StockMovements.SingleAsync()).VariantName);
    }

    [Fact]
    public async Task Color_stock_is_checked_per_color_not_product_total()
    {
        // Ürün toplamı 15 olsa da Kahve renginde 5 adet var; 6 adet düşülemez.
        using var t = new TestDb();
        var p = t.AddColoredProduct(siyah: 10, kahve: 5);
        var kahve = p.Colors.Single(c => c.Name == "Kahve");

        var r = await t.Stock().ChangeAsync(p.Id, kahve.Id, StockMovementType.Cikis, -6, null, "admin");

        Assert.False(r.Success);
        using var check = t.NewContext();
        Assert.Equal(5, (await check.ProductColors.FindAsync(kahve.Id))!.StockQuantity);
        Assert.Equal(15, (await check.Products.FindAsync(p.Id))!.StockQuantity);
    }

    [Fact]
    public async Task Color_of_another_product_is_rejected()
    {
        using var t = new TestDb();
        var a = t.AddColoredProduct(siyah: 10, kahve: 5);
        var b = t.AddProduct(stock: 10);

        var r = await t.Stock().ChangeAsync(b.Id, a.Colors[0].Id, StockMovementType.Giris, 1, null, "admin");

        Assert.False(r.Success);
    }

    [Fact]
    public async Task Count_sets_exact_value_and_records_difference()
    {
        using var t = new TestDb();
        var p = t.AddProduct(stock: 40);

        var r = await t.Stock().SetAsync(p.Id, null, StockMovementType.Sayim, 32, "sayım", "admin");

        Assert.True(r.Success);
        using var check = t.NewContext();
        Assert.Equal(32, (await check.Products.FindAsync(p.Id))!.StockQuantity);
        Assert.Equal(-8, (await check.StockMovements.SingleAsync()).Quantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10_000_001)]
    [InlineData(-10_000_001)]
    public async Task Invalid_amounts_are_rejected(int delta)
    {
        using var t = new TestDb();
        var p = t.AddProduct(stock: 10);
        Assert.False((await t.Stock().ChangeAsync(p.Id, null, StockMovementType.Giris, delta, null, "admin")).Success);
    }

    [Fact]
    public async Task Undo_reverses_a_manual_movement()
    {
        using var t = new TestDb();
        var p = t.AddProduct(stock: 10);
        var r = await t.Stock().ChangeAsync(p.Id, null, StockMovementType.Giris, 5, null, "admin");

        var undo = await t.Stock().UndoAsync(r.MovementId!.Value, "admin");

        Assert.True(undo.Success);
        using var check = t.NewContext();
        Assert.Equal(10, (await check.Products.FindAsync(p.Id))!.StockQuantity);
        Assert.Equal(2, await check.StockMovements.CountAsync());
    }

    [Fact]
    public async Task Order_movements_cannot_be_undone_from_scanner()
    {
        using var t = new TestDb();
        var p = t.AddProduct(stock: 10);
        var r = await t.Stock().ChangeAsync(p.Id, null, StockMovementType.Siparis, -2, null, "Sistem");

        Assert.False((await t.Stock().UndoAsync(r.MovementId!.Value, "admin")).Success);
    }
}
