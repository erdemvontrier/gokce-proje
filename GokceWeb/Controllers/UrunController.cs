using Dapper;
using GokceWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace GokceWeb.Controllers;

[Authorize]
public class UrunlerController : Controller
{
    private readonly string _baglanti;

    public UrunlerController(IConfiguration ayarlar)
    {
        _baglanti = ayarlar.GetConnectionString("GokceDb")!;    
    }

    public async Task<IActionResult> Index(int? kategoriId, string? ara)
    {
        ara = string.IsNullOrWhiteSpace(ara) ? null : ara.Trim();
        var arama = ara == null ? null : $"%{ara}%";

        using var db = new SqlConnection(_baglanti);

        var urunler = await db.QueryAsync<UrunKarti>("""
            SELECT u.UrunId, u.UrunKodu, u.UrunAdi, k.KategoriAdi, u.DuzineFiyati,
                   ISNULL(SUM(v.StokDuzine), 0) AS ToplamStok,
                   (SELECT MAX(r.ResimId) FROM UrunResimleri r WHERE r.UrunId = u.UrunId) AS ResimId
            FROM Urunler u
            JOIN Kategoriler k ON k.KategoriId = u.KategoriId
            LEFT JOIN UrunVaryantlari v ON v.UrunId = u.UrunId
            WHERE u.Aktif = 1
            AND (@kategoriId IS NULL OR u.KategoriId = @kategoriId)
            AND (@arama IS NULL OR u.UrunAdi LIKE @arama OR u.UrunKodu LIKE @arama)
              AND (@arama IS NULL OR u.UrunAdi LIKE @arama OR u.UrunKodu LIKE @arama)
            GROUP BY u.UrunId, u.UrunKodu, u.UrunAdi, k.KategoriAdi, u.DuzineFiyati
            ORDER BY u.UrunAdi
            """, new { kategoriId, arama });

        ViewData["Kategoriler"] = (await db.QueryAsync<Kategori>(
            "SELECT KategoriId, KategoriAdi FROM Kategoriler ORDER BY KategoriAdi")).ToList();
        ViewData["KategoriId"] = kategoriId;
        ViewData["Ara"] = ara;

        return View(urunler);
    }
    public async Task<IActionResult> Detay(int id)
    {
        using var db = new SqlConnection(_baglanti);

        var urun = await db.QuerySingleOrDefaultAsync<UrunDetay>("""
            SELECT u.UrunId, u.UrunKodu, u.UrunAdi, k.KategoriAdi, u.DuzineFiyati,
                   (SELECT MAX(r.ResimId) FROM UrunResimleri r WHERE r.UrunId = u.UrunId) AS ResimId
            FROM Urunler u
            JOIN Kategoriler k ON k.KategoriId = u.KategoriId
            WHERE u.UrunId = @id AND u.Aktif = 1
            """, new { id });

        if (urun == null) return NotFound();

        var varyantlar = await db.QueryAsync<VaryantSatiri>("""
            SELECT v.VaryantId, r.RenkAdi, b.BedenAdi, v.StokDuzine
            FROM UrunVaryantlari v
            JOIN Renkler r  ON r.RenkId  = v.RenkId
            JOIN Bedenler b ON b.BedenId = v.BedenId
            WHERE v.UrunId = @id
            ORDER BY r.RenkAdi, b.BedenId
            """, new { id });

        urun.Varyantlar = varyantlar.ToList();
        return View(urun);
    }
}