using System.Globalization;
using Dapper;
using GokceWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;

namespace GokceWeb.Controllers;

[Authorize(Roles = "Yonetici")]
public class UrunYonetimiController : Controller
{
    private const int EnBuyukResim = 5 * 1024 * 1024; // 5 MB

    private readonly string _baglanti;

    public UrunYonetimiController(IConfiguration ayarlar)
    {
        _baglanti = ayarlar.GetConnectionString("GokceDb")!;
    }

    // Ürün listesi
    public async Task<IActionResult> Index()
    {
        using var db = new SqlConnection(_baglanti);

        var urunler = await db.QueryAsync<UrunKarti>("""
            SELECT u.UrunId, u.UrunKodu, u.UrunAdi, k.KategoriAdi, u.DuzineFiyati,
                   ISNULL(SUM(v.StokDuzine), 0) AS ToplamStok,
                   (SELECT MAX(r.ResimId) FROM UrunResimleri r WHERE r.UrunId = u.UrunId) AS ResimId
            FROM Urunler u
            JOIN Kategoriler k ON k.KategoriId = u.KategoriId
            LEFT JOIN UrunVaryantlari v ON v.UrunId = u.UrunId
            GROUP BY u.UrunId, u.UrunKodu, u.UrunAdi, k.KategoriAdi, u.DuzineFiyati
            ORDER BY u.UrunAdi
            """);

        return View(urunler);
    }

    // Boş form (yeni ürün) veya dolu form (düzenleme)
    public async Task<IActionResult> Form(int? id)
    {
        using var db = new SqlConnection(_baglanti);
        var form = new UrunFormu();

        if (id != null)
        {
            var urun = await db.QuerySingleOrDefaultAsync<UrunFormu>("""
                SELECT UrunId, UrunKodu, UrunAdi, KategoriId,
                       REPLACE(CONVERT(VARCHAR(20), DuzineFiyati), '.', ',') AS Fiyat,
                       (SELECT MAX(r.ResimId) FROM UrunResimleri r WHERE r.UrunId = u.UrunId) AS ResimId
                FROM Urunler u
                WHERE UrunId = @id
                """, new { id });

            if (urun == null) return NotFound();
            form = urun;
        }

        await KategorileriYukle(db);
        return View(form);
    }

    [HttpPost]
    public async Task<IActionResult> Kaydet(UrunFormu form)
    {
        using var db = new SqlConnection(_baglanti);

        // 1) Fotoğrafı oku ve kontrol et
        byte[]? resim = null;
        string? icerikTipi = null;

        if (form.Resim != null)
        {
            if (form.Resim.Length > EnBuyukResim)
            {
                ModelState.AddModelError("Resim", "Fotoğraf en çok 5 MB olabilir.");
            }
            else
            {
                using var bellek = new MemoryStream();
                await form.Resim.CopyToAsync(bellek);
                resim = bellek.ToArray();
                icerikTipi = ResimTipi(resim);

                if (icerikTipi == null)
                    ModelState.AddModelError("Resim", "JPG, PNG veya WebP biçiminde bir fotoğraf seçin.");
            }
        }

        // 2) Fiyatı sayıya çevir
        var fiyat = 0m;
        if (ModelState.IsValid)
        {
            fiyat = decimal.Parse(form.Fiyat.Replace(',', '.'), CultureInfo.InvariantCulture);
            if (fiyat <= 0) ModelState.AddModelError("Fiyat", "Fiyat sıfırdan büyük olmalı.");
        }

        if (!ModelState.IsValid) return await FormaDon(db, form);

        // 3) Ürünü ve fotoğrafı birlikte kaydet
        await db.OpenAsync();
        using var islem = db.BeginTransaction();

        try
        {
            if (form.UrunId == 0)
            {
                form.UrunId = await db.ExecuteScalarAsync<int>("""
                    INSERT INTO Urunler (UrunKodu, UrunAdi, DuzineFiyati, KategoriId)
                    OUTPUT INSERTED.UrunId
                    VALUES (@UrunKodu, @UrunAdi, @fiyat, @KategoriId)
                    """, new { form.UrunKodu, form.UrunAdi, fiyat, form.KategoriId }, islem);
            }
            else
            {
                var degisen = await db.ExecuteAsync("""
                    UPDATE Urunler
                    SET UrunKodu = @UrunKodu, UrunAdi = @UrunAdi,
                        DuzineFiyati = @fiyat, KategoriId = @KategoriId
                    WHERE UrunId = @UrunId
                    """, new { form.UrunKodu, form.UrunAdi, fiyat, form.KategoriId, form.UrunId }, islem);

                if (degisen == 0) return NotFound();
            }

            if (resim != null)
            {
                await db.ExecuteAsync("""
                    DELETE FROM UrunResimleri WHERE UrunId = @UrunId;

                    INSERT INTO UrunResimleri (UrunId, Resim, IcerikTipi)
                    VALUES (@UrunId, @resim, @icerikTipi);
                    """, new { form.UrunId, resim, icerikTipi }, islem);
            }

            islem.Commit();
        }
        catch (SqlException hata) when (hata.Number is 2627 or 2601)
        {
            // UNIQUE kısıtı: bu ürün kodu başka üründe var
            islem.Rollback();
            ModelState.AddModelError("UrunKodu", "Bu ürün kodu başka bir üründe kullanılıyor.");
            return await FormaDon(db, form);
        }

        TempData["Mesaj"] = $"{form.UrunAdi} kaydedildi.";
        return RedirectToAction("Index");
    }

    private async Task<IActionResult> FormaDon(SqlConnection db, UrunFormu form)
    {
        await KategorileriYukle(db);
        return View("Form", form);
    }

    private async Task KategorileriYukle(SqlConnection db)
    {
        var kategoriler = await db.QueryAsync<Kategori>(
            "SELECT KategoriId, KategoriAdi FROM Kategoriler ORDER BY KategoriAdi");

        ViewData["Kategoriler"] = new SelectList(kategoriler, "KategoriId", "KategoriAdi");
    }

    // Dosyanın adına değil, ilk baytlarına bakar
    private static string? ResimTipi(byte[] b)
    {
        if (b.Length < 12) return null;
        if (b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return "image/jpeg";
        if (b[0] == 0x89 && b[1] == 'P' && b[2] == 'N' && b[3] == 'G') return "image/png";
        if (b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' &&
            b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P') return "image/webp";
        return null;
    }
}