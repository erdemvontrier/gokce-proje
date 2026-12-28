using Dapper;
using GokceWeb.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace GokceWeb.Controllers;

public class UrunlerController : Controller
{
    private readonly string _baglanti;

    public UrunlerController(IConfiguration ayarlar)
    {
        _baglanti = ayarlar.GetConnectionString("GokceDb")!;
    }

    public async Task<IActionResult> Index()
    {
        using var db = new SqlConnection(_baglanti);

        var urunler = await db.QueryAsync<UrunKarti>("""
            SELECT u.UrunId, u.UrunKodu, u.UrunAdi, k.KategoriAdi, u.DuzineFiyati,
                   ISNULL(SUM(v.StokDuzine), 0) AS ToplamStok
            FROM Urunler u
            JOIN Kategoriler k ON k.KategoriId = u.KategoriId
            LEFT JOIN UrunVaryantlari v ON v.UrunId = u.UrunId
            GROUP BY u.UrunId, u.UrunKodu, u.UrunAdi, k.KategoriAdi, u.DuzineFiyati
            ORDER BY u.UrunAdi
            """);

        return View(urunler);
    }
}