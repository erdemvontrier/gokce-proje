using System.Security.Claims;
using Dapper;
using GokceWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace GokceWeb.Controllers;

[Authorize(Roles = "Firma")]
public class SepetController : Controller
{
    private readonly string _baglanti;

    public SepetController(IConfiguration ayarlar)
    {
        _baglanti = ayarlar.GetConnectionString("GokceDb")!;
    }

    // Giriş yapan firmanın numarası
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

        // Ürün sepette varsa miktarını değiştir, yoksa ekle
        await db.ExecuteAsync("""
            UPDATE SepetKalemleri SET Duzine = @duzine
            WHERE FirmaId = @FirmaId AND VaryantId = @varyantId;

            IF @@ROWCOUNT = 0
                INSERT INTO SepetKalemleri (FirmaId, VaryantId, Duzine)
                VALUES (@FirmaId, @varyantId, @duzine);
            """, new { FirmaId, varyantId, duzine });

        TempData["Mesaj"] = "Ürün sepete eklendi.";
        return RedirectToAction("Detay", "Urunler", new { id = urunId });
    }
}