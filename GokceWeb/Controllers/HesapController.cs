using System.Security.Claims;
using Dapper;
using GokceWeb.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace GokceWeb.Controllers;

public class HesapController : Controller
{
    private readonly string _baglanti;

    public HesapController(IConfiguration ayarlar)
    {
        _baglanti = ayarlar.GetConnectionString("GokceDb")!;
    }

    public IActionResult Giris()
    {
        return View(new GirisFormu());
    }

    [HttpPost]
    public async Task<IActionResult> Giris(GirisFormu form)
    {
        if (!ModelState.IsValid) return View(form);

        using var db = new SqlConnection(_baglanti);

        // Kullanıcıyı e-postasıyla bul
        var k = await db.QuerySingleOrDefaultAsync<Kullanici>("""
            SELECT k.KullaniciId, k.SifreHash, k.Rol, k.FirmaId, f.FirmaAdi
            FROM Kullanicilar k
            LEFT JOIN Firmalar f ON f.FirmaId = k.FirmaId
            WHERE k.Eposta = @Eposta
            """, new { form.Eposta });

        // Şifreyi kontrol et
        var dogru = k != null && new PasswordHasher<string>()
            .VerifyHashedPassword("", k.SifreHash, form.Sifre) != PasswordVerificationResult.Failed;

        if (k == null || !dogru)
        {
            ModelState.AddModelError("", "E-posta veya şifre hatalı.");
            return View(form);
        }

        // Giriş yapan kişinin bilgilerini oturuma yaz
        var bilgiler = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, k.KullaniciId.ToString()),
            new(ClaimTypes.Name, k.FirmaAdi ?? "Yönetici"),
            new(ClaimTypes.Role, k.Rol)
        };
        if (k.FirmaId != null) bilgiler.Add(new Claim("FirmaId", k.FirmaId.Value.ToString()));

        var kimlik = new ClaimsIdentity(bilgiler, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(kimlik));

        return k.Rol == "Yonetici"
     ? RedirectToAction("Index", "Rapor")
     : RedirectToAction("Index", "Urunler");
    }

    [HttpPost]
    public async Task<IActionResult> Cikis()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Giris");
    }
}