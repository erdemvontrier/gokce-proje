using Dapper;
using GokceWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace GokceWeb.Controllers;

[Authorize(Roles = "Yonetici")]
public class StokController : Controller
{
    private readonly string _baglanti;

    public StokController(IConfiguration ayarlar)
    {
        _baglanti = ayarlar.GetConnectionString("GokceDb")!;
    }

    // Bir ürünün renk, beden, stok ve hareket geçmişi
    public async Task<IActionResult> Index(int id)
    {
        using var db = new SqlConnection(_baglanti);

        var sayfa = await db.QuerySingleOrDefaultAsync<StokSayfasi>(
            "SELECT UrunId, UrunAdi FROM Urunler WHERE UrunId = @id", new { id });

        if (sayfa == null) return NotFound();

        sayfa.Varyantlar = (await db.QueryAsync<VaryantSatiri>("""
            SELECT v.VaryantId, r.RenkAdi, b.BedenAdi, v.StokDuzine
            FROM UrunVaryantlari v
            JOIN Renkler r  ON r.RenkId  = v.RenkId
            JOIN Bedenler b ON b.BedenId = v.BedenId
            WHERE v.UrunId = @id
            ORDER BY r.RenkAdi, b.BedenId
            """, new { id })).ToList();

        sayfa.Renkler = (await db.QueryAsync<string>("SELECT RenkAdi FROM Renkler ORDER BY RenkAdi")).ToList();
        sayfa.Bedenler = (await db.QueryAsync<string>("SELECT BedenAdi FROM Bedenler ORDER BY BedenId")).ToList();

        sayfa.Hareketler = (await db.QueryAsync<StokHareketi>("""
            SELECT TOP 30 h.Tarih, r.RenkAdi, b.BedenAdi, h.Degisim, h.Aciklama
            FROM StokHareketleri h
            JOIN UrunVaryantlari v ON v.VaryantId = h.VaryantId
            JOIN Renkler r         ON r.RenkId    = v.RenkId
            JOIN Bedenler b        ON b.BedenId   = v.BedenId
            WHERE v.UrunId = @id
            ORDER BY h.HareketId DESC
            """, new { id })).ToList();

        return View(sayfa);
    }

    // Ürüne yeni renk ve beden ekler
    [HttpPost]
    public async Task<IActionResult> VaryantEkle(int id, string? renk, string? beden, int stok)
    {
        renk = renk?.Trim();
        beden = beden?.Trim();

        if (string.IsNullOrEmpty(renk) || renk.Length > 50 ||
            string.IsNullOrEmpty(beden) || beden.Length > 20)
        {
            TempData["Hata"] = "Renk ve bedeni yazın.";
            return RedirectToAction("Index", new { id });
        }

        if (stok < 0 || stok > 10000)
        {
            TempData["Hata"] = "Stok 0 ile 10.000 arasında olmalı.";
            return RedirectToAction("Index", new { id });
        }

        using var db = new SqlConnection(_baglanti);

        try
        {
            await db.ExecuteAsync("""
                SET XACT_ABORT ON;
                BEGIN TRANSACTION;

                IF NOT EXISTS (SELECT 1 FROM Renkler WHERE RenkAdi = @renk)
                    INSERT INTO Renkler (RenkAdi) VALUES (@renk);

                IF NOT EXISTS (SELECT 1 FROM Bedenler WHERE BedenAdi = @beden)
                    INSERT INTO Bedenler (BedenAdi) VALUES (@beden);

                INSERT INTO UrunVaryantlari (UrunId, RenkId, BedenId, StokDuzine)
                SELECT @id, r.RenkId, b.BedenId, @stok
                FROM Renkler r
                CROSS JOIN Bedenler b
                WHERE r.RenkAdi = @renk AND b.BedenAdi = @beden;

                IF @stok > 0
                    INSERT INTO StokHareketleri (VaryantId, Degisim, Aciklama)
                    VALUES (SCOPE_IDENTITY(), @stok, N'İlk stok girişi');

                COMMIT TRANSACTION;
                """, new { id, renk, beden, stok });

            TempData["Mesaj"] = $"{renk}, {beden} eklendi.";
        }
        catch (SqlException hata) when (hata.Number is 2627 or 2601)
        {
            TempData["Hata"] = "Bu renk ve beden bu üründe zaten var.";
        }

        return RedirectToAction("Index", new { id });
    }

    // Stoğu artırır, eksi sayı yazılırsa azaltır ve hareketi kaydeder
    [HttpPost]
    public async Task<IActionResult> Degistir(int id, int varyantId, int miktar, string? aciklama)
    {
        if (miktar == 0 || miktar < -10000 || miktar > 10000)
        {
            TempData["Hata"] = "Eklenecek veya çıkarılacak düzineyi yazın.";
            return RedirectToAction("Index", new { id });
        }

        aciklama = string.IsNullOrWhiteSpace(aciklama)
            ? (miktar > 0 ? "Stok girişi" : "Stok çıkışı")
            : aciklama.Trim();
        if (aciklama.Length > 200) aciklama = aciklama[..200];

        using var db = new SqlConnection(_baglanti);

        var degisen = await db.ExecuteScalarAsync<int>("""
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;

            UPDATE UrunVaryantlari
            SET StokDuzine = StokDuzine + @miktar
            WHERE VaryantId = @varyantId AND UrunId = @id
              AND StokDuzine + @miktar >= 0;

            DECLARE @sonuc INT = @@ROWCOUNT;

            IF @sonuc = 1
                INSERT INTO StokHareketleri (VaryantId, Degisim, Aciklama)
                VALUES (@varyantId, @miktar, @aciklama);

            COMMIT TRANSACTION;
            SELECT @sonuc;
            """, new { id, varyantId, miktar, aciklama });

        if (degisen == 1) TempData["Mesaj"] = "Stok güncellendi.";
        else TempData["Hata"] = "Stokta olandan fazlası çıkarılamaz.";

        return RedirectToAction("Index", new { id });
    }
}