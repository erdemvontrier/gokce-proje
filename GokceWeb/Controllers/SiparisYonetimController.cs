using Dapper;
using GokceWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace GokceWeb.Controllers;

[Authorize(Roles = "Yonetici")]
public class SiparisYonetimiController : Controller
{
    private readonly string _baglanti;

    public SiparisYonetimiController(IConfiguration ayarlar)
    {
        _baglanti = ayarlar.GetConnectionString("GokceDb")!;
    }

    // Bütün siparişler, istenirse tek bir durum
    public async Task<IActionResult> Index(string? durum)
    {
        using var db = new SqlConnection(_baglanti);

        var siparisler = await db.QueryAsync<SiparisOzeti>("""
            SELECT TOP 100 s.SiparisId, f.FirmaAdi, s.Tarih, s.Durum,
                   SUM(k.Duzine) AS ToplamDuzine, SUM(k.Tutar) AS ToplamTutar
            FROM Siparisler s
            JOIN Firmalar f         ON f.FirmaId   = s.FirmaId
            JOIN SiparisKalemleri k ON k.SiparisId = s.SiparisId
            WHERE @durum IS NULL OR s.Durum = @durum
            GROUP BY s.SiparisId, f.FirmaAdi, s.Tarih, s.Durum
            ORDER BY s.SiparisId DESC
            """, new { durum });

        ViewData["Durum"] = durum;
        return View(siparisler);
    }

    public async Task<IActionResult> Detay(int id)
    {
        using var db = new SqlConnection(_baglanti);

        var siparis = await db.QuerySingleOrDefaultAsync<SiparisOzeti>("""
            SELECT s.SiparisId, f.FirmaAdi, s.Tarih, s.Durum
            FROM Siparisler s
            JOIN Firmalar f ON f.FirmaId = s.FirmaId
            WHERE s.SiparisId = @id
            """, new { id });

        if (siparis == null) return NotFound();

        siparis.Satirlar = (await db.QueryAsync<SiparisSatiri>("""
            SELECT u.UrunAdi, r.RenkAdi, b.BedenAdi, k.Duzine, k.DuzineFiyati, k.Tutar
            FROM SiparisKalemleri k
            JOIN UrunVaryantlari v ON v.VaryantId = k.VaryantId
            JOIN Urunler u         ON u.UrunId    = v.UrunId
            JOIN Renkler r         ON r.RenkId    = v.RenkId
            JOIN Bedenler b        ON b.BedenId   = v.BedenId
            WHERE k.SiparisId = @id
            ORDER BY u.UrunAdi, r.RenkAdi, b.BedenAdi
            """, new { id })).ToList();

        siparis.ToplamTutar = siparis.Satirlar.Sum(s => s.Tutar);
        return View(siparis);
    }

    [HttpPost]
    public async Task<IActionResult> DurumDegistir(int id, string eskiDurum, string yeniDurum)
    {
        // İzin verilen geçişler
        var uygun = (eskiDurum, yeniDurum) is
            ("Yeni", "Hazırlanıyor") or
            ("Hazırlanıyor", "Teslim edildi") or
            ("Yeni", "İptal") or
            ("Hazırlanıyor", "İptal");

        if (!uygun)
        {
            TempData["Hata"] = "Sipariş bu duruma geçirilemez.";
            return RedirectToAction("Detay", new { id });
        }

        using var db = new SqlConnection(_baglanti);

        // İptalde stok ve borcu trg_SiparisIptal kendiliğinden geri alır
        var degisen = await db.ExecuteAsync("""
            UPDATE Siparisler
            SET Durum = @yeniDurum
            WHERE SiparisId = @id AND Durum = @eskiDurum
            """, new { id, eskiDurum, yeniDurum });

        if (degisen == 1) TempData["Mesaj"] = $"Sipariş {id}: {yeniDurum}";
        else TempData["Hata"] = "Siparişin durumu bu sırada değişmiş. Güncel halini kontrol edin.";

        return RedirectToAction("Detay", new { id });
    }

    // Düzine istekleri, bekleyenler en üstte
    public async Task<IActionResult> Istekler()
    {
        using var db = new SqlConnection(_baglanti);

        var istekler = await db.QueryAsync<Istek>("""
            SELECT TOP 100 i.IstekId, f.FirmaAdi, u.UrunId, u.UrunAdi, r.RenkAdi, b.BedenAdi,
                   i.Duzine, v.StokDuzine, i.Tarih, i.Durum
            FROM DuzineIstekleri i
            JOIN Firmalar f        ON f.FirmaId   = i.FirmaId
            JOIN UrunVaryantlari v ON v.VaryantId = i.VaryantId
            JOIN Urunler u         ON u.UrunId    = v.UrunId
            JOIN Renkler r         ON r.RenkId    = v.RenkId
            JOIN Bedenler b        ON b.BedenId   = v.BedenId
            ORDER BY CASE WHEN i.Durum = N'Bekliyor' THEN 0 ELSE 1 END, i.IstekId DESC
            """);

        return View(istekler);
    }

    [HttpPost]
    public async Task<IActionResult> IstekCevapla(int id, bool onay)
    {
        using var db = new SqlConnection(_baglanti);

        var durum = onay ? "Onaylandı" : "Reddedildi";

        var degisen = await db.ExecuteAsync("""
            UPDATE DuzineIstekleri
            SET Durum = @durum
            WHERE IstekId = @id AND Durum = N'Bekliyor'
            """, new { id, durum });

        if (degisen == 1) TempData["Mesaj"] = $"İstek: {durum}";
        else TempData["Hata"] = "Bu istek daha önce cevaplanmış.";

        return RedirectToAction("Istekler");
    }

    // Menüdeki bildirim sayıları
    [ResponseCache(NoStore = true)]
    public async Task<IActionResult> Sayilar()
    {
        using var db = new SqlConnection(_baglanti);

        var sayilar = await db.QuerySingleAsync<BildirimSayilari>("""
            SELECT (SELECT COUNT(*) FROM Siparisler      WHERE Durum = N'Yeni')     AS Siparis,
                   (SELECT COUNT(*) FROM DuzineIstekleri WHERE Durum = N'Bekliyor') AS Istek
            """);

        return Json(sayilar);
    }
}