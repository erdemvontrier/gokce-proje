using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace GokceWeb.Controllers;

[Authorize(Roles = "Firma")]
public class IstekController : Controller
{
    private readonly string _baglanti;

    public IstekController(IConfiguration ayarlar)
    {
        _baglanti = ayarlar.GetConnectionString("GokceDb")!;
    }

    private int FirmaId => int.Parse(User.FindFirstValue("FirmaId")!);

    [HttpPost]
    public async Task<IActionResult> Ekle(int urunId, int varyantId, int duzine)
    {
        if (duzine < 1 || duzine > 1000)
        {
            TempData["Hata"] = "Düzine sayısı 1 ile 1000 arasında olmalı.";
            return RedirectToAction("Detay", "Urunler", new { id = urunId });
        }

        using var db = new SqlConnection(_baglanti);

        // Bekleyen isteği varsa miktarını değiştir, yoksa yeni istek ekle
        await db.ExecuteAsync("""
            UPDATE DuzineIstekleri SET Duzine = @duzine, Tarih = SYSDATETIME()
            WHERE FirmaId = @FirmaId AND VaryantId = @varyantId AND Durum = N'Bekliyor';

            IF @@ROWCOUNT = 0
                INSERT INTO DuzineIstekleri (FirmaId, VaryantId, Duzine)
                VALUES (@FirmaId, @varyantId, @duzine);
            """, new { FirmaId, varyantId, duzine });

        TempData["Mesaj"] = "İsteğiniz iletildi. Durumunu Hesabım sayfasından izleyebilirsiniz.";
        return RedirectToAction("Detay", "Urunler", new { id = urunId });
    }
}