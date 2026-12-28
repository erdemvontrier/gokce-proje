USE GokceDb;
GO
CREATE OR ALTER PROCEDURE SiparisVer
    @FirmaId   INT,
    @VaryantId INT,
    @Duzine    INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Fiyat DECIMAL(10,2), @Bakiye DECIMAL(12,2), @Limit DECIMAL(12,2), @SiparisId INT;

    BEGIN TRANSACTION;

    -- Firmanın limitini oku
    SELECT @Limit = BorcLimiti
    FROM Firmalar WITH (UPDLOCK)
    WHERE FirmaId = @FirmaId;

    -- Stoğu düş
    UPDATE UrunVaryantlari
    SET StokDuzine = StokDuzine - @Duzine
    WHERE VaryantId = @VaryantId AND StokDuzine >= @Duzine;

    IF @@ROWCOUNT = 0
        THROW 50001, N'Yeterli stok yok.', 1;

    -- Ürünün güncel fiyatını bul
    SELECT @Fiyat = u.DuzineFiyati
    FROM UrunVaryantlari v
    JOIN Urunler u ON u.UrunId = v.UrunId
    WHERE v.VaryantId = @VaryantId;

    -- Siparişi ve kalemini yaz
    INSERT INTO Siparisler (FirmaId) VALUES (@FirmaId);
    SET @SiparisId = SCOPE_IDENTITY();

    INSERT INTO SiparisKalemleri (SiparisId, VaryantId, Duzine, DuzineFiyati)
    VALUES (@SiparisId, @VaryantId, @Duzine, @Fiyat);

    -- Borcu yaz
    INSERT INTO CariHareketler (FirmaId, Tutar, Aciklama)
    VALUES (@FirmaId, -(@Duzine * @Fiyat), CONCAT(N'Sipariş ', @SiparisId));

    -- Borç limiti aşıldı mı?
    SELECT @Bakiye = SUM(Tutar) FROM CariHareketler WHERE FirmaId = @FirmaId;

    IF @Bakiye < -@Limit
        THROW 50002, N'Borç limiti aşılıyor.', 1;

    COMMIT TRANSACTION;

    SELECT @SiparisId AS SiparisNo, @Bakiye AS YeniBakiye;
END;
GO

CREATE OR ALTER VIEW vw_FirmaBakiye
AS
SELECT f.FirmaId, f.FirmaAdi, f.BorcLimiti,
       ISNULL(SUM(c.Tutar), 0) AS Bakiye
FROM Firmalar f
LEFT JOIN CariHareketler c ON c.FirmaId = f.FirmaId
GROUP BY f.FirmaId, f.FirmaAdi, f.BorcLimiti;
GO

CREATE OR ALTER TRIGGER trg_SiparisIptal
ON Siparisler
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    -- İptal edilmiş sipariş yeniden açılamaz
    IF EXISTS (SELECT 1 FROM inserted i
               JOIN deleted d ON d.SiparisId = i.SiparisId
               WHERE d.Durum = N'İptal' AND i.Durum <> N'İptal')
        THROW 50003, N'İptal edilen sipariş yeniden açılamaz.', 1;

    -- Yeni iptal edilen siparişlerin stoğunu geri ekle
    UPDATE v
    SET v.StokDuzine = v.StokDuzine + x.Duzine
    FROM UrunVaryantlari v
    JOIN (SELECT sk.VaryantId, SUM(sk.Duzine) AS Duzine
          FROM inserted i
          JOIN deleted d ON d.SiparisId = i.SiparisId
          JOIN SiparisKalemleri sk ON sk.SiparisId = i.SiparisId
          WHERE i.Durum = N'İptal' AND d.Durum <> N'İptal'
          GROUP BY sk.VaryantId) x ON x.VaryantId = v.VaryantId;

    -- Borcu geri al
    INSERT INTO CariHareketler (FirmaId, Tutar, Aciklama)
    SELECT i.FirmaId, SUM(sk.Tutar), CONCAT(N'İptal: sipariş ', i.SiparisId)
    FROM inserted i
    JOIN deleted d ON d.SiparisId = i.SiparisId
    JOIN SiparisKalemleri sk ON sk.SiparisId = i.SiparisId
    WHERE i.Durum = N'İptal' AND d.Durum <> N'İptal'
    GROUP BY i.FirmaId, i.SiparisId;
END;
GO
