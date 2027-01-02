using System.Globalization;
using Dapper;
using GokceWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using GokceWeb.Veri;
using System.Text.RegularExpressions;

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

    // Ürün listesi (aktif ürünler veya arşiv)
    public async Task<IActionResult> Index(bool arsiv = false)
    {
        using var db = new SqlConnection(_baglanti);

        var urunler = await db.QueryAsync<UrunKarti>("""
            SELECT u.UrunId, u.UrunKodu, u.UrunAdi, k.KategoriAdi, u.DuzineFiyati, u.Aktif,
                   ISNULL(SUM(v.StokDuzine), 0) AS ToplamStok,
                   (SELECT MAX(r.ResimId) FROM UrunResimleri r WHERE r.UrunId = u.UrunId) AS ResimId
            FROM Urunler u
            JOIN Kategoriler k ON k.KategoriId = u.KategoriId
            LEFT JOIN UrunVaryantlari v ON v.UrunId = u.UrunId
            WHERE u.Aktif = @aktif
            GROUP BY u.UrunId, u.UrunKodu, u.UrunAdi, k.KategoriAdi, u.DuzineFiyati, u.Aktif
            ORDER BY u.UrunAdi
            """, new { aktif = !arsiv });

        ViewData["Kategoriler"] = (await db.QueryAsync<Kategori>(
            "SELECT KategoriId, KategoriAdi FROM Kategoriler ORDER BY KategoriAdi")).ToList();
        ViewData["Arsiv"] = arsiv;
        ViewData["ArsivSayisi"] = await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM Urunler WHERE Aktif = 0");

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
            if (!Para.Coz(form.Fiyat, out fiyat) || fiyat <= 0)
                ModelState.AddModelError("Fiyat", "Fiyatı 240 veya 240,50 biçiminde, sıfırdan büyük yazın.");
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

    [HttpPost]
    public async Task<IActionResult> KategoriEkle(string? ad)
    {
        ad = ad?.Trim();
        if (string.IsNullOrEmpty(ad) || ad.Length > 50)
        {
            TempData["Hata"] = "Kategori adını yazın (en çok 50 karakter).";
            return RedirectToAction("Index");
        }

        using var db = new SqlConnection(_baglanti);
        try
        {
            await db.ExecuteAsync("INSERT INTO Kategoriler (KategoriAdi) VALUES (@ad)", new { ad });
            TempData["Mesaj"] = $"{ad} kategorisi eklendi.";
        }
        catch (SqlException hata) when (hata.Number is 2627 or 2601)
        {
            TempData["Hata"] = "Bu kategori zaten var.";
        }

        return RedirectToAction("Index");
    }

    [HttpPost]
    public async Task<IActionResult> Arsivle(int id)
    {
        using var db = new SqlConnection(_baglanti);

        var yeniDurum = await db.ExecuteScalarAsync<bool?>("""
            UPDATE Urunler
            SET Aktif = CASE WHEN Aktif = 1 THEN 0 ELSE 1 END
            OUTPUT INSERTED.Aktif
            WHERE UrunId = @id
            """, new { id });

        if (yeniDurum == null) return NotFound();

        // Ürün arşive kaldırıldıysa sepetlerde bekleyen kalemlerini temizle
        if (!yeniDurum.Value)
        {
            await db.ExecuteAsync("""
                DELETE s
                FROM SepetKalemleri s
                JOIN UrunVaryantlari v ON v.VaryantId = s.VaryantId
                WHERE v.UrunId = @id
                """, new { id });
        }

        TempData["Mesaj"] = yeniDurum.Value ? "Ürün arşivden çıkarıldı." : "Ürün arşive kaldırıldı.";
        return RedirectToAction("Index", new { arsiv = yeniDurum.Value });
    }

    [HttpPost]
    public async Task<IActionResult> TopluFiyatGuncelle(int? kategoriId, string? oran)
    {
        oran = oran?.Trim() ?? "";
        if (!Regex.IsMatch(oran, @"^-?[0-9]{1,3}([.,][0-9]{1,2})?$"))
        {
            TempData["Hata"] = "Oranı sayı olarak yazın (örnek: 10 veya -5,5).";
            return RedirectToAction("Index");
        }

        var yuzde = decimal.Parse(oran.Replace(',', '.'), CultureInfo.InvariantCulture);
        if (yuzde == 0 || yuzde <= -100 || yuzde > 500)
        {
            TempData["Hata"] = "Oran -99 ile 500 arasında ve sıfırdan farklı olmalı.";
            return RedirectToAction("Index");
        }

        using var db = new SqlConnection(_baglanti);

        var degisen = await db.ExecuteAsync("""
            UPDATE Urunler
            SET DuzineFiyati = ROUND(DuzineFiyati * (1 + @yuzde / 100.0), 2)
            WHERE Aktif = 1
            AND (@kategoriId IS NULL OR KategoriId = @kategoriId)
            AND ROUND(DuzineFiyati * (1 + @yuzde / 100.0), 2) > 0
            """, new { kategoriId, yuzde });

        TempData["Mesaj"] = degisen > 0
            ? $"{degisen} ürünün fiyatı %{(yuzde > 0 ? "+" : "")}{yuzde} güncellendi."
            : "Güncellenecek ürün bulunamadı.";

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