using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using PraffLeather.Controllers;
using PraffLeather.Controllers.Admin;
using PraffLeather.Data;
using PraffLeather.Services;

namespace PraffLeather.Tests;

/// <summary>
/// Yetkilendirme kuralları attribute'lar ile tanımlı. Bu testler, yeni bir controller eklenirken
/// yanlışlıkla yetkisiz bırakılmasını yakalar.
/// </summary>
public class AdminAuthorizationTests
{
    private static readonly Type[] AdminControllers = typeof(AdminBaseController).Assembly.GetTypes()
        .Where(t => t.Namespace == typeof(AdminBaseController).Namespace && typeof(Controller).IsAssignableFrom(t) && !t.IsAbstract)
        .ToArray();

    [Fact]
    public void Admin_base_controller_requires_AdminOnly_policy()
    {
        var attr = typeof(AdminBaseController).GetCustomAttribute<AuthorizeAttribute>(inherit: true);
        Assert.Equal("AdminOnly", attr?.Policy);
    }

    [Fact]
    public void Every_admin_controller_inherits_the_admin_policy()
    {
        Assert.NotEmpty(AdminControllers);
        // Tek istisna: eski /admin/giris adresini ortak giriş sayfasına yönlendiren controller.
        var unprotected = AdminControllers
            .Where(t => t != typeof(AdminAuthController) && !typeof(AdminBaseController).IsAssignableFrom(t))
            .Select(t => t.Name).ToList();
        Assert.Empty(unprotected);
    }

    [Fact]
    public void No_admin_panel_action_allows_anonymous_access()
    {
        var anonymous = AdminControllers
            .Where(t => typeof(AdminBaseController).IsAssignableFrom(t))
            .SelectMany(t => t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            .Where(m => m.GetCustomAttribute<AllowAnonymousAttribute>() != null)
            .Select(m => $"{m.DeclaringType!.Name}.{m.Name}").ToList();
        Assert.Empty(anonymous);
    }

    [Fact]
    public void Admin_logout_requires_admin_and_only_login_redirect_is_anonymous()
    {
        var methods = typeof(AdminAuthController).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
        foreach (var m in methods)
        {
            var anonymous = m.GetCustomAttribute<AllowAnonymousAttribute>() != null;
            var policy = m.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
            Assert.True(anonymous ? m.Name == "Login" : policy == "AdminOnly", $"{m.Name} korumasız");
        }
    }

    [Theory]
    [InlineData(typeof(ProductsController))]
    [InlineData(typeof(CartController))]
    [InlineData(typeof(CheckoutController))]
    public void Catalog_cart_and_checkout_require_approved_customer(Type controller)
    {
        Assert.Equal(AuthSchemes.ApprovedPolicy, controller.GetCustomAttribute<AuthorizeAttribute>()?.Policy);
        Assert.DoesNotContain(controller.GetMethods(), m => m.GetCustomAttribute<AllowAnonymousAttribute>() != null);
    }
}

public class CustomerSessionTests
{
    [Fact]
    public void Customer_principal_carries_approval_and_cannot_act_as_admin()
    {
        var approved = AuthSchemes.CustomerPrincipal(new() { Id = 1, FirstName = "A", Email = "a@ornek.com", IsApproved = true });
        var pending = AuthSchemes.CustomerPrincipal(new() { Id = 2, FirstName = "B", Email = "b@ornek.com", IsApproved = false });

        Assert.True(approved.IsApprovedCustomer());
        Assert.False(pending.IsApprovedCustomer());
        Assert.False(approved.IsInRole(AuthSchemes.AdminRole));
        Assert.Equal(1, approved.UserId());
    }

    [Fact]
    public void Admin_principal_is_not_a_customer()
    {
        var admin = AuthSchemes.AdminPrincipal(new() { Id = 1, FullName = "Yönetici", Email = "admin@ornek.com" });
        Assert.True(admin.IsInRole(AuthSchemes.AdminRole));
        Assert.False(admin.IsApprovedCustomer());
    }

    /// <summary>Çerez doğrulama olayını gerçek akıştaki gibi çalıştırır.</summary>
    private static async Task<CookieValidatePrincipalContext> ValidateAsync(TestDb t, ClaimsPrincipal principal)
    {
        var services = new ServiceCollection()
            .AddSingleton<AppDbContext>(t.NewContext())
            .AddSingleton<IAuthenticationService, NoopAuthenticationService>()
            .BuildServiceProvider();
        var http = new DefaultHttpContext { RequestServices = services };
        var scheme = new AuthenticationScheme(AuthSchemes.Customer, null, typeof(CookieAuthenticationHandler));
        var ctx = new CookieValidatePrincipalContext(http, scheme, new CookieAuthenticationOptions(),
            new AuthenticationTicket(principal, AuthSchemes.Customer));
        await AuthSchemes.ValidateCustomer(ctx);
        return ctx;
    }

    [Fact]
    public async Task Valid_session_is_kept()
    {
        using var t = new TestDb();
        var u = t.AddUser();
        var ctx = await ValidateAsync(t, AuthSchemes.CustomerPrincipal(u));
        Assert.NotNull(ctx.Principal);
        Assert.False(ctx.ShouldRenew);
    }

    [Fact]
    public async Task Session_is_dropped_after_password_change()
    {
        using var t = new TestDb();
        var u = t.AddUser();
        var oldSession = AuthSchemes.CustomerPrincipal(u);
        u.SecurityStamp = Guid.NewGuid().ToString("N"); // şifre değişince damga yenilenir
        t.Db.SaveChanges();

        Assert.Null((await ValidateAsync(t, oldSession)).Principal);
    }

    [Fact]
    public async Task Session_is_dropped_when_account_is_deactivated()
    {
        using var t = new TestDb();
        var u = t.AddUser();
        var session = AuthSchemes.CustomerPrincipal(u);
        u.IsActive = false;
        t.Db.SaveChanges();

        Assert.Null((await ValidateAsync(t, session)).Principal);
    }

    [Fact]
    public async Task Approval_by_admin_is_applied_without_new_login()
    {
        using var t = new TestDb();
        var u = t.AddUser(approved: false);
        var session = AuthSchemes.CustomerPrincipal(u);
        u.IsApproved = true;
        t.Db.SaveChanges();

        var ctx = await ValidateAsync(t, session);

        Assert.True(ctx.Principal!.IsApprovedCustomer());
        Assert.True(ctx.ShouldRenew);
    }

    private sealed class NoopAuthenticationService : IAuthenticationService
    {
        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) => Task.FromResult(AuthenticateResult.NoResult());
        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
    }
}

public class PasswordTests
{
    [Fact]
    public void Hash_verifies_only_the_right_password()
    {
        var svc = new PasswordService();
        var hash = svc.Hash("OrnekSifre123");
        Assert.NotEqual("OrnekSifre123", hash);
        Assert.True(svc.Verify(hash, "OrnekSifre123"));
        Assert.False(svc.Verify(hash, "orneksifre123"));
        Assert.False(svc.Verify("", "OrnekSifre123"));
        Assert.False(svc.Verify("bozuk-ozet", "OrnekSifre123"));
    }

    [Fact]
    public void Same_password_gets_different_hashes() // her özet rastgele tuz içerir
    {
        var svc = new PasswordService();
        Assert.NotEqual(svc.Hash("OrnekSifre123"), svc.Hash("OrnekSifre123"));
    }

    [Theory]
    [InlineData("kisa1", false)]
    [InlineData("sadeceharf", false)]
    [InlineData("12345678", false)]
    [InlineData("harf1234", true)]
    public void Password_strength(string password, bool ok) => Assert.Equal(ok, PasswordService.StrengthError(password) == null);
}
