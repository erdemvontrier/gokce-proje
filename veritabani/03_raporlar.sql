USE GokceDb;
GO
-- EN ÇOK SATANLAR
SELECT RANK() OVER (ORDER BY SUM(sk.Duzine) DESC) AS Sira,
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
ORDER BY Sira;

-- AYLIK SATIŞ
SELECT YEAR(s.Tarih)  AS Yil,
       MONTH(s.Tarih) AS Ay,
       COUNT(DISTINCT s.SiparisId) AS SiparisSayisi,
       SUM(sk.Tutar)  AS Ciro
FROM Siparisler s
JOIN SiparisKalemleri sk ON sk.SiparisId = s.SiparisId
WHERE s.Durum <> N'İptal'
GROUP BY YEAR(s.Tarih), MONTH(s.Tarih)
ORDER BY Yil, Ay;

-- STOK DURUMU
SELECT u.UrunAdi, r.RenkAdi, b.BedenAdi, v.StokDuzine,
       CASE
           WHEN v.StokDuzine = 0  THEN N'Tükendi'
           WHEN v.StokDuzine < 10 THEN N'Kritik'
           ELSE N'Yeterli'
       END AS StokDurumu
FROM UrunVaryantlari v
JOIN Urunler u  ON u.UrunId  = v.UrunId
JOIN Renkler r  ON r.RenkId  = v.RenkId
JOIN Bedenler b ON b.BedenId = v.BedenId
ORDER BY v.StokDuzine;

SELECT f.FirmaAdi, SUM(sk.Tutar) AS ToplamAlis
FROM Firmalar f
JOIN Siparisler s        ON s.FirmaId    = f.FirmaId
JOIN SiparisKalemleri sk ON sk.SiparisId = s.SiparisId
WHERE s.Durum <> N'İptal'
GROUP BY f.FirmaAdi
ORDER BY ToplamAlis DESC;