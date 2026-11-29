using Microsoft.EntityFrameworkCore;
using PraffLeather.Services;

namespace PraffLeather.Tests;

public class CartServiceTests
{
    [Fact]
    public async Task Add_creates_cart_line_for_customer()
    {
        using var t = new TestDb();
        var u = t.AddUser();
        var p = t.AddProduct(stock: 50);

        var r = await t.Cart(u).AddAsync(p.Id, null, 5);

        Assert.True(r.Success);
        using var check = t.NewContext();
        var cart = await check.Carts.Include(c => c.Items).SingleAsync();
        Assert.Equal(u.Id, cart.UserId);
        Assert.Equal(5, cart.Items.Single().Quantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(100_001)]
    public async Task Invalid_quantity_is_rejected(int qty)
    {
        using var t = new TestDb();
        var p = t.AddProduct();
        Assert.False((await t.Cart(t.AddUser()).AddAsync(p.Id, null, qty)).Success);
    }

    [Fact]
    public async Task Adding_same_product_twice_increases_the_line()
    {
        using var t = new TestDb();
        var u = t.AddUser();
        var p = t.AddProduct(stock: 50);
        var cart = t.Cart(u);

        await cart.AddAsync(p.Id, null, 5);
        await cart.AddAsync(p.Id, null, 3);

        using var check = t.NewContext();
        Assert.Equal(8, (await check.CartItems.SingleAsync()).Quantity);
    }

    [Fact]
    public async Task Minimum_order_is_enforced()
    {
        using var t = new TestDb();
        var p = t.AddProduct(stock: 100, minOrder: 10);
        var cart = t.Cart(t.AddUser());

        Assert.False((await cart.AddAsync(p.Id, null, 9)).Success);
        Assert.True((await cart.AddAsync(p.Id, null, 10)).Success);
    }

    [Fact]
    public async Task Minimum_order_counts_all_colors_together()
    {
        // Minimum 10 adet: 7 Siyah + 3 Kahve = 10 geçerli; Siyah 6'ya düşerse toplam 9 olur ve reddedilir.
        using var t = new TestDb();
        var p = t.AddColoredProduct(siyah: 50, kahve: 50, minOrder: 10);
        var cart = t.Cart(t.AddUser());

        Assert.True((await cart.AddAsync(p.Id, "Siyah", 10)).Success);
        Assert.True((await cart.AddAsync(p.Id, "Kahve", 3)).Success);
        var siyahLine = (await cart.GetAsync()).Lines.Single(l => l.ColorName == "Siyah");

        Assert.True((await cart.UpdateAsync(siyahLine.ItemId, 7)).Success);
        Assert.False((await cart.UpdateAsync(siyahLine.ItemId, 6)).Success);
    }

    [Fact]
    public async Task Colored_product_requires_a_valid_color()
    {
        using var t = new TestDb();
        var p = t.AddColoredProduct(siyah: 10, kahve: 10);
        var cart = t.Cart(t.AddUser());

        Assert.False((await cart.AddAsync(p.Id, null, 1)).Success);
        Assert.False((await cart.AddAsync(p.Id, "Mavi", 1)).Success);
        Assert.True((await cart.AddAsync(p.Id, "siyah", 1)).Success); // büyük/küçük harf duyarsız
    }

    [Fact]
    public async Task Color_stock_limits_the_line_even_if_other_color_has_stock()
    {
        using var t = new TestDb();
        var p = t.AddColoredProduct(siyah: 100, kahve: 4);
        var cart = t.Cart(t.AddUser());

        Assert.False((await cart.AddAsync(p.Id, "Kahve", 5)).Success);
        Assert.True((await cart.AddAsync(p.Id, "Kahve", 4)).Success);
    }

    [Fact]
    public async Task Inactive_product_or_category_cannot_be_added()
    {
        using var t = new TestDb();
        var passive = t.AddProduct(active: false);
        var inPassiveCategory = t.AddProduct(category: t.AddCategory(active: false));
        var cart = t.Cart(t.AddUser());

        Assert.False((await cart.AddAsync(passive.Id, null, 1)).Success);
        Assert.False((await cart.AddAsync(inPassiveCategory.Id, null, 1)).Success);
    }

    [Fact]
    public async Task Customer_cannot_change_another_customers_cart_line()
    {
        using var t = new TestDb();
        var p = t.AddProduct(stock: 50);
        await t.Cart(t.AddUser()).AddAsync(p.Id, null, 5);
        var otherItemId = (await t.Db.CartItems.SingleAsync()).Id;

        var intruder = t.Cart(t.AddUser());
        await intruder.AddAsync(p.Id, null, 1); // kendi sepeti olsun

        Assert.False((await intruder.UpdateAsync(otherItemId, 50)).Success);
        Assert.False((await intruder.RemoveAsync(otherItemId)).Success);
        using var check = t.NewContext();
        Assert.Equal(5, (await check.CartItems.FindAsync(otherItemId))!.Quantity);
    }

    [Fact]
    public async Task Guest_cart_is_merged_into_customer_cart_after_login()
    {
        using var t = new TestDb();
        var u = t.AddUser();
        var p = t.AddProduct(stock: 100);
        await t.Cart(u).AddAsync(p.Id, null, 4);

        var guest = new PraffLeather.Models.Cart();
        guest.Items.Add(new PraffLeather.Models.CartItem { ProductId = p.Id, Quantity = 6 });
        t.Db.Carts.Add(guest);
        await t.Db.SaveChangesAsync();

        await t.Cart(u, guestCartToken: guest.Token).MergeGuestCartAsync(u.Id);

        using var check = t.NewContext();
        var cart = await check.Carts.Include(c => c.Items).SingleAsync();
        Assert.Equal(u.Id, cart.UserId);
        Assert.Equal(10, cart.Items.Single().Quantity);
    }

    [Fact]
    public void Annotate_marks_stock_and_minimum_problems()
    {
        var view = new CartView
        {
            Lines =
            {
                new CartLine { ProductId = 1, ColorName = "Siyah", Quantity = 3, Stock = 10, MinOrder = 10, Available = true },
                new CartLine { ProductId = 1, ColorName = "Kahve", Quantity = 4, Stock = 10, MinOrder = 10, Available = true },
                new CartLine { ProductId = 2, Quantity = 20, Stock = 5, MinOrder = 1, Available = true },
                new CartLine { ProductId = 3, Quantity = 1, Stock = 0, MinOrder = 1, Available = true },
                new CartLine { ProductId = 4, Quantity = 1, Stock = 9, MinOrder = 1, Available = false },
                new CartLine { ProductId = 5, Quantity = 2, Stock = 9, MinOrder = 1, Available = true },
            }
        };

        CartService.Annotate(view);

        Assert.Contains("minimum", view.Lines[0].Problem);   // 3 + 4 = 7 < 10
        Assert.Contains("minimum", view.Lines[1].Problem);
        Assert.Contains("yalnızca", view.Lines[2].Problem);  // stoktan fazla
        Assert.Contains("kalmadı", view.Lines[3].Problem);
        Assert.Contains("satışta değil", view.Lines[4].Problem);
        Assert.Null(view.Lines[5].Problem);
        Assert.True(view.HasProblems);
    }
}
