using Dapper;
using GokceWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace GokceWeb.Controllers;

[Authorize(Roles = "Yonetici")]
public class RaporController : Controller
{
    private readonly string _baglanti;

    public RaporController(IConfiguration ayarlar)
    {
        _baglanti = ayarlar.GetConnectionString("GokceDb")!;
    }

    public async Task<IActionResult> Index()
    {
        using var db = new SqlConnection(_baglanti);

        var sayfa = new RaporSayfasi();

        // Yeni sipariş sayısı
        sayfa.YeniSiparisSayisi = await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM Siparisler WHERE Durum = N'Yeni'");

        // Eksi bakiyelerin toplamı = firmalardan toplam alacak
        sayfa.ToplamAlacak = await db.ExecuteScalarAsync<decimal>("""
            SELECT ISNULL(SUM(-Bakiye), 0)
            FROM vw_FirmaBakiye
            WHERE Bakiye < 0
            """);

        // Bu ayki (iptal edilmemiş) ciro
        sayfa.BuAyCiro = await db.ExecuteScalarAsync<decimal>("""
            SELECT ISNULL(SUM(sk.Tutar), 0)
            FROM Siparisler s
            JOIN SiparisKalemleri sk ON sk.SiparisId = s.SiparisId
            WHERE s.Durum <> N'İptal'
              AND YEAR(s.Tarih) = YEAR(SYSDATETIME())
              AND MONTH(s.Tarih) = MONTH(SYSDATETIME())
            """);

        // En çok satan ilk 20 varyant
        sayfa.EnCokSatanlar = (await db.QueryAsync<EnCokSatanSatiri>("""
            SELECT TOP 20
                   RANK() OVER (ORDER BY SUM(sk.Duzine) DESC) AS Sira,
                   u.UrunAdi, r.RenkAdi, b.BedenAdi,
                   SUM(sk.Duzine) AS SatilanDuzine,
                   SUM(sk.Tutar)  AS Ciro
            FROM SiparisKalemleri sk
            JOIN Siparisler s      ON s.SiparisId = sk.SiparisId
            JOIN UrunVaryantlari v ON v.VaryantId = sk.VaryantId
            JOIN Urunler u         ON u.UrunId    = v.UrunId
            JOIN Renkler r         ON r.RenkId    = v.RenkId
            JOIN Bedenler b        ON b.BedenId   = v.BedenId
            WHERE s.Durum <> N'İptal'
            GROUP BY u.UrunAdi, r.RenkAdi, b.BedenAdi
            ORDER BY Sira
            """)).ToList();

        // Aylık satışlar (en yeni ay üstte)
        sayfa.AylikSatislar = (await db.QueryAsync<AylikSatisSatiri>("""
            SELECT TOP 12
                   YEAR(s.Tarih)  AS Yil,
                   MONTH(s.Tarih) AS Ay,
                   COUNT(DISTINCT s.SiparisId) AS SiparisSayisi,
                   SUM(sk.Tutar)  AS Ciro
            FROM Siparisler s
            JOIN SiparisKalemleri sk ON sk.SiparisId = s.SiparisId
            WHERE s.Durum <> N'İptal'
            GROUP BY YEAR(s.Tarih), MONTH(s.Tarih)
            ORDER BY Yil DESC, Ay DESC
            """)).ToList();

        // Kritik ve tükenen stoklar (10 düzineden az olanlar)
        sayfa.KritikStoklar = (await db.QueryAsync<StokDurumSatiri>("""
            SELECT u.UrunId, u.UrunAdi, r.RenkAdi, b.BedenAdi, v.StokDuzine,
                   CASE
                       WHEN v.StokDuzine = 0  THEN N'Tükendi'
                       WHEN v.StokDuzine < 10 THEN N'Kritik'
                       ELSE N'Yeterli'
                   END AS StokDurumu
            FROM UrunVaryantlari v
            JOIN Urunler u  ON u.UrunId  = v.UrunId
            JOIN Renkler r  ON r.RenkId  = v.RenkId
            JOIN Bedenler b ON b.BedenId = v.BedenId
            WHERE v.StokDuzine < 10
            ORDER BY v.StokDuzine, u.UrunAdi
            """)).ToList();

        sayfa.KritikStokSayisi = sayfa.KritikStoklar.Count;

        // Firma bazlı toplam alış
        sayfa.FirmaAlislari = (await db.QueryAsync<FirmaAlisSatiri>("""
            SELECT f.FirmaId, f.FirmaAdi, SUM(sk.Tutar) AS ToplamAlis
            FROM Firmalar f
            JOIN Siparisler s        ON s.FirmaId    = f.FirmaId
            JOIN SiparisKalemleri sk ON sk.SiparisId = s.SiparisId
            WHERE s.Durum <> N'İptal'
            GROUP BY f.FirmaId, f.FirmaAdi
            ORDER BY ToplamAlis DESC
            """)).ToList();

        // Son 10 sipariş
        sayfa.SonSiparisler = (await db.QueryAsync<SiparisOzeti>("""
            SELECT TOP 10 s.SiparisId, f.FirmaAdi, s.Tarih, s.Durum,
                   SUM(k.Duzine) AS ToplamDuzine, SUM(k.Tutar) AS ToplamTutar
            FROM Siparisler s
            JOIN Firmalar f         ON f.FirmaId   = s.FirmaId
            JOIN SiparisKalemleri k ON k.SiparisId = s.SiparisId
            GROUP BY s.SiparisId, f.FirmaAdi, s.Tarih, s.Durum
            ORDER BY s.SiparisId DESC
            """)).ToList();

        return View(sayfa);
    }
}