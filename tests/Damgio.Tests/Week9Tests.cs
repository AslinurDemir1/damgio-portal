using System.Reflection;
using Damgio.Web.Auth;
using Damgio.Web.Controllers;
using Damgio.Web.Controllers.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Damgio.Tests;

/// <summary>Hafta 9 — güvenlik incelemesi: yetki taraması ve token iptali kuralları.</summary>
public class Week9Tests
{
    /// <summary>Bilerek herkese açık olan controller'lar. Buraya ekleme yapmak bilinçli bir karardır.</summary>
    private static readonly Type[] PublicControllers =
    [
        typeof(HomeController),
        typeof(AccountController),
        typeof(CustomerCardController), // girişi kendi içinde kontrol edip returnUrl ile yönlendirir
    ];

    [Fact]
    public void EveryAction_RequiresLogin_UnlessExplicitlyPublic()
    {
        var unprotected = typeof(HomeController).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract && !PublicControllers.Contains(t))
            .Where(t => !t.IsDefined(typeof(AuthorizeAttribute), inherit: true))
            .SelectMany(t => t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            .Where(m => !m.IsSpecialName && !m.IsDefined(typeof(NonActionAttribute), inherit: true))
            .Where(m => !m.IsDefined(typeof(AuthorizeAttribute), inherit: true))
            .Select(m => $"{m.DeclaringType!.Name}.{m.Name}")
            .ToList();

        // Giriş yapılan uç nokta doğal olarak herkese açıktır.
        Assert.Equal([$"{nameof(AuthController)}.{nameof(AuthController.CreateToken)}"], unprotected);
    }

    [Fact]
    public void StampHash_MatchesOnlyTheCurrentStamp_AndHidesIt()
    {
        var hash = JwtTokenService.HashSecurityStamp("STAMP-1");

        Assert.DoesNotContain("STAMP-1", hash);
        Assert.True(JwtTokenService.IsStampCurrent(hash, "STAMP-1"));
        Assert.False(JwtTokenService.IsStampCurrent(hash, "STAMP-2"));
        Assert.False(JwtTokenService.IsStampCurrent(null, "STAMP-1"));
        Assert.False(JwtTokenService.IsStampCurrent(hash, null));
    }
}
