using System.Security.Claims;
using Dapper;
using GokceWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace GokceWeb.Controllers;

[Authorize(Roles = "Firma")]
public class HesabimController : Controller
{
    private readonly string _baglanti;

    public HesabimController(IConfiguration ayarlar)
    {
        _baglanti = ayarlar.GetConnectionString("GokceDb")!;
    }

    private int FirmaId => int.Parse(User.FindFirstValue("FirmaId")!);

    // Bakiye, siparişler ve hesap hareketleri
    public async Task<IActionResult> Index()
    {
        using var db = new SqlConnection(_baglanti);

        var sayfa = await db.QuerySingleAsync<HesabimSayfasi>(
            "SELECT Bakiye, BorcLimiti FROM vw_FirmaBakiye WHERE FirmaId = @FirmaId", new { FirmaId });

        sayfa.Siparisler = (await db.QueryAsync<SiparisOzeti>("""
            SELECT s.SiparisId, s.Tarih, s.Durum,
                   SUM(k.Duzine) AS ToplamDuzine, SUM(k.Tutar) AS ToplamTutar
            FROM Siparisler s
            JOIN SiparisKalemleri k ON k.SiparisId = s.SiparisId
            WHERE s.FirmaId = @FirmaId
            GROUP BY s.SiparisId, s.Tarih, s.Durum
            ORDER BY s.SiparisId DESC
            """, new { FirmaId })).ToList();

        sayfa.Hareketler = (await db.QueryAsync<CariHareket>("""
            SELECT TOP 20 Tarih, Aciklama, Tutar
            FROM CariHareketler
            WHERE FirmaId = @FirmaId
            ORDER BY HareketId DESC
            """, new { FirmaId })).ToList();

        sayfa.Istekler = (await db.QueryAsync<Istek>("""
            SELECT u.UrunAdi, r.RenkAdi, b.BedenAdi, i.Duzine, i.Tarih, i.Durum
            FROM DuzineIstekleri i
            JOIN UrunVaryantlari v ON v.VaryantId = i.VaryantId
            JOIN Urunler u         ON u.UrunId    = v.UrunId
            JOIN Renkler r         ON r.RenkId    = v.RenkId
            JOIN Bedenler b        ON b.BedenId   = v.BedenId
            WHERE i.FirmaId = @FirmaId
            ORDER BY i.IstekId DESC
            """, new { FirmaId })).ToList();

        return View(sayfa);
    }

    // Tek bir siparişin içeriği
    public async Task<IActionResult> Siparis(int id)
    {
        using var db = new SqlConnection(_baglanti);

        // FirmaId şartı sayesinde firma başkasının siparişini açamaz
        var siparis = await db.QuerySingleOrDefaultAsync<SiparisOzeti>("""
            SELECT SiparisId, Tarih, Durum
            FROM Siparisler
            WHERE SiparisId = @id AND FirmaId = @FirmaId
            """, new { id, FirmaId });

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

        siparis.ToplamDuzine = siparis.Satirlar.Sum(s => s.Duzine);
        siparis.ToplamTutar = siparis.Satirlar.Sum(s => s.Tutar);

        return View(siparis);
    }

    // Son satın alımım düğmesi
    public async Task<IActionResult> SonSiparis()
    {
        using var db = new SqlConnection(_baglanti);

        var id = await db.ExecuteScalarAsync<int?>("""
            SELECT TOP 1 SiparisId FROM Siparisler
            WHERE FirmaId = @FirmaId AND Durum <> N'İptal'
            ORDER BY SiparisId DESC
            """, new { FirmaId });

        if (id == null)
        {
            TempData["Hata"] = "Henüz bir siparişiniz yok.";
            return RedirectToAction("Index");
        }

        return RedirectToAction("Siparis", new { id });
    }

    // Eski siparişin ürünlerini yeniden sepete koyar
    [HttpPost]
    public async Task<IActionResult> TekrarAl(int id)
    {
        using var db = new SqlConnection(_baglanti);

        var eklenen = await db.ExecuteAsync("""
            INSERT INTO SepetKalemleri (FirmaId, VaryantId, Duzine)
            SELECT s.FirmaId, k.VaryantId, k.Duzine
            FROM SiparisKalemleri k
            JOIN Siparisler s ON s.SiparisId = k.SiparisId
            WHERE s.SiparisId = @id AND s.FirmaId = @FirmaId
              AND NOT EXISTS (SELECT 1 FROM SepetKalemleri x
                              WHERE x.FirmaId = s.FirmaId AND x.VaryantId = k.VaryantId)
            """, new { id, FirmaId });

        TempData["Mesaj"] = eklenen > 0
            ? "Siparişteki ürünler sepete eklendi."
            : "Bu ürünler zaten sepetinizde.";

        return RedirectToAction("Index", "Sepet");
    }
}