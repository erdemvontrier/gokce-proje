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

    // Sepet sayfası
    public async Task<IActionResult> Index()
    {
        using var db = new SqlConnection(_baglanti);

        var satirlar = (await db.QueryAsync<SepetSatiri>("""
            SELECT s.VaryantId, u.UrunId, u.UrunAdi, r.RenkAdi, b.BedenAdi,
                   s.Duzine, v.StokDuzine, u.DuzineFiyati
            FROM SepetKalemleri s
            JOIN UrunVaryantlari v ON v.VaryantId = s.VaryantId
            JOIN Urunler u         ON u.UrunId    = v.UrunId
            JOIN Renkler r         ON r.RenkId    = v.RenkId
            JOIN Bedenler b        ON b.BedenId   = v.BedenId
            WHERE s.FirmaId = @FirmaId
            ORDER BY u.UrunAdi, r.RenkAdi, b.BedenAdi
            """, new { FirmaId })).ToList();

        ViewData["Bakiye"] = await db.ExecuteScalarAsync<decimal>(
            "SELECT Bakiye FROM vw_FirmaBakiye WHERE FirmaId = @FirmaId", new { FirmaId });

        return View(satirlar);
    }

    [HttpPost]
    public async Task<IActionResult> Sil(int varyantId)
    {
        using var db = new SqlConnection(_baglanti);

        await db.ExecuteAsync("""
            DELETE FROM SepetKalemleri
            WHERE FirmaId = @FirmaId AND VaryantId = @varyantId
            """, new { FirmaId, varyantId });

        return RedirectToAction("Index");
    }

    [HttpPost]
    public async Task<IActionResult> Onayla()
    {
        using var db = new SqlConnection(_baglanti);

        try
        {
            var siparisNo = await db.ExecuteScalarAsync<int>(
                "EXEC SepetiOnayla @FirmaId", new { FirmaId });

            TempData["Mesaj"] = $"Siparişiniz alındı. Sipariş numaranız: {siparisNo}";
        }
        catch (SqlException hata) when (hata.Number >= 50000)
        {
            // Prosedürdeki THROW mesajları: stok yetersiz, limit aşıldı, sepet boş
            TempData["Hata"] = hata.Message;
        }

        return RedirectToAction("Index");
    }
}