IF DB_ID('GokceDb') IS NULL
    CREATE DATABASE GokceDb;
GO
USE GokceDb;
GO
GO

-- SEPET
IF OBJECT_ID('SepetKalemleri') IS NULL
    CREATE TABLE SepetKalemleri (
        FirmaId   INT NOT NULL,
        VaryantId INT NOT NULL,
        Duzine    INT NOT NULL CHECK (Duzine > 0),
        CONSTRAINT PK_Sepet PRIMARY KEY (FirmaId, VaryantId),
        CONSTRAINT FK_Sepet_Firmalar FOREIGN KEY (FirmaId) REFERENCES Firmalar(FirmaId),
        CONSTRAINT FK_Sepet_Varyant  FOREIGN KEY (VaryantId) REFERENCES UrunVaryantlari(VaryantId)
    )   
GO
-- KATEGORİLER
IF OBJECT_ID('Kategoriler') IS NULL
    CREATE TABLE Kategoriler (
        KategoriId  INT IDENTITY(1,1) PRIMARY KEY,
        KategoriAdi NVARCHAR(50) NOT NULL UNIQUE
    );
GO
IF NOT EXISTS (SELECT 1 FROM Kategoriler WHERE KategoriAdi = N'Çorap')
    INSERT INTO Kategoriler (KategoriAdi) VALUES (N'Çorap');
IF NOT EXISTS (SELECT 1 FROM Kategoriler WHERE KategoriAdi = N'Eşofman')
    INSERT INTO Kategoriler (KategoriAdi) VALUES (N'Eşofman');
GO

-- RENKLER
IF OBJECT_ID('Renkler') IS NULL
    CREATE TABLE Renkler (
        RenkId  INT IDENTITY(1,1) PRIMARY KEY,
        RenkAdi NVARCHAR(50) NOT NULL UNIQUE
    );
GO
IF NOT EXISTS (SELECT 1 FROM Renkler)
    INSERT INTO Renkler (RenkAdi)
    VALUES (N'Kırmızı'), (N'Yeşil'), (N'Beyaz'), (N'Siyah');
GO

-- BEDENLER
IF OBJECT_ID('Bedenler') IS NULL
    CREATE TABLE Bedenler (
        BedenId  INT IDENTITY(1,1) PRIMARY KEY,
        BedenAdi NVARCHAR(20) NOT NULL UNIQUE
    );
GO
IF NOT EXISTS (SELECT 1 FROM Bedenler)
    INSERT INTO Bedenler (BedenAdi)
    VALUES (N'36-40'), (N'40-44'), (N'S'), (N'M'), (N'L');
GO

-- ÜRÜNLER
IF OBJECT_ID('Urunler') IS NULL
    CREATE TABLE Urunler (
        UrunId       INT IDENTITY(1,1) PRIMARY KEY,
        UrunKodu     VARCHAR(20)   NOT NULL UNIQUE,
        UrunAdi      NVARCHAR(100) NOT NULL,
        DuzineFiyati DECIMAL(10,2) NOT NULL CHECK (DuzineFiyati > 0),
        KategoriId   INT NOT NULL,
        CONSTRAINT FK_Urunler_Kategoriler
            FOREIGN KEY (KategoriId) REFERENCES Kategoriler(KategoriId)
    );
GO
IF NOT EXISTS (SELECT 1 FROM Urunler WHERE UrunKodu = 'CRP-001')
    INSERT INTO Urunler (UrunKodu, UrunAdi, DuzineFiyati, KategoriId)
    SELECT 'CRP-001', N'Pamuklu Soket Çorap', 240.00, KategoriId
    FROM Kategoriler WHERE KategoriAdi = N'Çorap';
IF NOT EXISTS (SELECT 1 FROM Urunler WHERE UrunKodu = 'ESF-001')
    INSERT INTO Urunler (UrunKodu, UrunAdi, DuzineFiyati, KategoriId)
    SELECT 'ESF-001', N'Kadın Eşofman Altı', 3000.00, KategoriId
    FROM Kategoriler WHERE KategoriAdi = N'Eşofman';
GO

SELECT u.UrunKodu, u.UrunAdi, u.DuzineFiyati, k.KategoriAdi
FROM Urunler u
JOIN Kategoriler k ON k.KategoriId = u.KategoriId;

-- ÜRÜN VARYANTLARI
IF OBJECT_ID('UrunVaryantlari') IS NULL
    CREATE TABLE UrunVaryantlari (
        VaryantId  INT IDENTITY(1,1) PRIMARY KEY,
        UrunId     INT NOT NULL,
        RenkId     INT NOT NULL,
        BedenId    INT NOT NULL,
        StokDuzine INT NOT NULL DEFAULT 0 CHECK (StokDuzine >= 0),
        CONSTRAINT FK_Varyant_Urunler  FOREIGN KEY (UrunId)  REFERENCES Urunler(UrunId),
        CONSTRAINT FK_Varyant_Renkler  FOREIGN KEY (RenkId)  REFERENCES Renkler(RenkId),
        CONSTRAINT FK_Varyant_Bedenler FOREIGN KEY (BedenId) REFERENCES Bedenler(BedenId),
        CONSTRAINT UQ_Varyant UNIQUE (UrunId, RenkId, BedenId)
    );
GO

IF NOT EXISTS (SELECT 1 FROM UrunVaryantlari)
    INSERT INTO UrunVaryantlari (UrunId, RenkId, BedenId, StokDuzine)
    SELECT u.UrunId, r.RenkId, b.BedenId, 50
    FROM Urunler u
    CROSS JOIN Renkler r
    CROSS JOIN Bedenler b
    WHERE u.UrunKodu = 'CRP-001'
      AND r.RenkAdi  IN (N'Siyah', N'Beyaz')
      AND b.BedenAdi IN (N'36-40', N'40-44');
GO
-- FİRMALAR
IF OBJECT_ID('Firmalar') IS NULL
    CREATE TABLE Firmalar(
        FirmaId INT IDENTITY(1,1) PRIMARY KEY,
        FirmaAdi NVARCHAR(100) NOT NULL UNIQUE,
        Telefon VARCHAR(20) NULL,
        BorcLimiti DECIMAL(12,2) NULL CHECK (BorcLimiti>=0)
    );
GO
IF NOT EXISTS(SELECT 1 FROM Firmalar)
    INSERT INTO Firmalar (FirmaAdi,Telefon,BorcLimiti)
    VALUES (N'Örnek Market', '0555 000 00 01', 50000),
           (N'Deneme Giyim', '0555 000 00 02', NULL);
GO

-- CARİ HAREKETLER
IF OBJECT_ID('CariHareketler') IS NULL
   CREATE TABLE CariHareketler (
        HareketId INT IDENTITY(1,1) PRIMARY KEY,
        FirmaId INT NOT NULL,
        Tutar DECIMAL(12,2) NOT NULL CHECK (Tutar <> 0),
        Aciklama NVARCHAR(200) NOT NULL,
        Tarih DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
        CONSTRAINT FK_Cari_Firmalar FOREIGN KEY (FirmaId) REFERENCES Firmalar(FirmaId)
    );

GO
IF NOT EXISTS (SELECT 1 FROM CariHareketler)
    INSERT INTO CariHareketler (FirmaId, Tutar, Aciklama)
    SELECT FirmaId, 5000, N'Ödeme' FROM Firmalar WHERE FirmaAdi = N'Örnek Market'
    UNION ALL
    SELECT FirmaId, -2000, N'Mal alımı' FROM Firmalar WHERE FirmaAdi = N'Deneme Giyim';
GO

-- SİPARİŞLER
IF OBJECT_ID('Siparisler') IS NULL
    CREATE TABLE Siparisler (
        SiparisId INT IDENTITY(1,1) PRIMARY KEY,
        FirmaId   INT NOT NULL,
        Tarih     DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
        Durum     NVARCHAR(20) NOT NULL DEFAULT N'Yeni'
                  CHECK (Durum IN (N'Yeni', N'Hazırlanıyor', N'Teslim edildi', N'İptal')),
        CONSTRAINT FK_Siparis_Firmalar FOREIGN KEY (FirmaId) REFERENCES Firmalar(FirmaId)
    );
GO

-- SİPARİŞ KALEMLERİ
IF OBJECT_ID('SiparisKalemleri') IS NULL
    CREATE TABLE SiparisKalemleri (
        KalemId      INT IDENTITY(1,1) PRIMARY KEY,
        SiparisId    INT NOT NULL,
        VaryantId    INT NOT NULL,
        Duzine       INT NOT NULL CHECK (Duzine > 0),
        DuzineFiyati DECIMAL(10,2) NOT NULL CHECK (DuzineFiyati > 0),
        Tutar        AS (Duzine * DuzineFiyati),
        CONSTRAINT FK_Kalem_Siparisler FOREIGN KEY (SiparisId) REFERENCES Siparisler(SiparisId),
        CONSTRAINT FK_Kalem_Varyant    FOREIGN KEY (VaryantId) REFERENCES UrunVaryantlari(VaryantId),
        CONSTRAINT UQ_Kalem UNIQUE (SiparisId, VaryantId)
    );
GO

SELECT u.UrunAdi, r.RenkAdi, b.BedenAdi, v.StokDuzine
FROM UrunVaryantlari v
JOIN Urunler u ON u.UrunId = v.UrunId
JOIN Renkler r ON r.RenkId = v.RenkId
JOIN Bedenler b ON b.BedenId = v.BedenId
WHERE r.RenkAdi = N'Siyah';

SELECT f.FirmaAdi, ISNULL(SUM(c.Tutar), 0) AS Bakiye
FROM Firmalar f
LEFT JOIN CariHareketler c ON c.FirmaId = f.FirmaId
GROUP BY f.FirmaAdi;

-- KULLANICILAR
IF OBJECT_ID('Kullanicilar') IS NULL
    CREATE TABLE Kullanicilar (
        KullaniciId INT IDENTITY(1,1) PRIMARY KEY,
        Eposta      VARCHAR(150)  NOT NULL UNIQUE,
        SifreHash   VARCHAR(200)  NOT NULL,
        Rol         VARCHAR(10)   NOT NULL,
        FirmaId     INT NULL,
        CONSTRAINT FK_Kullanici_Firmalar FOREIGN KEY (FirmaId) REFERENCES Firmalar(FirmaId),
        CONSTRAINT CK_Kullanici_Rol CHECK (
            (Rol = 'Yonetici' AND FirmaId IS NULL) OR
            (Rol = 'Firma'    AND FirmaId IS NOT NULL))
    );
GO

-- ÜRÜN RESİMLERİ
IF OBJECT_ID('UrunResimleri') IS NULL
    CREATE TABLE UrunResimleri (
        ResimId    INT IDENTITY(1,1) PRIMARY KEY,
        UrunId     INT NOT NULL,
        Resim      VARBINARY(MAX) NOT NULL,
        IcerikTipi VARCHAR(30) NOT NULL,
        CONSTRAINT FK_Resim_Urunler FOREIGN KEY (UrunId) REFERENCES Urunler(UrunId)
    );
GO

-- İSTEKLER
IF OBJECT_ID('DuzineIstekleri') IS NULL
    CREATE TABLE DuzineIstekleri (
        IstekId   INT IDENTITY(1,1) PRIMARY KEY,
        FirmaId   INT NOT NULL,
        VaryantId INT NOT NULL,
        Duzine    INT NOT NULL CHECK (Duzine > 0),
        Tarih     DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
        Durum     NVARCHAR(20) NOT NULL DEFAULT N'Bekliyor'
                  CHECK (Durum IN (N'Bekliyor', N'Onaylandı', N'Reddedildi')),
        CONSTRAINT FK_Istek_Firmalar FOREIGN KEY (FirmaId) REFERENCES Firmalar(FirmaId),
        CONSTRAINT FK_Istek_Varyant  FOREIGN KEY (VaryantId) REFERENCES UrunVaryantlari(VaryantId)
    );
GO

USE GokceDb;
GO

-- SEPET
IF OBJECT_ID('SepetKalemleri') IS NULL
    CREATE TABLE SepetKalemleri (
        FirmaId   INT NOT NULL,
        VaryantId INT NOT NULL,
        Duzine    INT NOT NULL CHECK (Duzine > 0),
        CONSTRAINT PK_Sepet PRIMARY KEY (FirmaId, VaryantId),
        CONSTRAINT FK_Sepet_Firmalar FOREIGN KEY (FirmaId) REFERENCES Firmalar(FirmaId),
        CONSTRAINT FK_Sepet_Varyant  FOREIGN KEY (VaryantId) REFERENCES UrunVaryantlari(VaryantId)
    );
GO

-- KATEGORİLER
IF OBJECT_ID('Kategoriler') IS NULL
    CREATE TABLE Kategoriler (
        KategoriId  INT IDENTITY(1,1) PRIMARY KEY,
        KategoriAdi NVARCHAR(50) NOT NULL UNIQUE
    );
GO
IF NOT EXISTS (SELECT 1 FROM Kategoriler WHERE KategoriAdi = N'Çorap')
    INSERT INTO Kategoriler (KategoriAdi) VALUES (N'Çorap');
IF NOT EXISTS (SELECT 1 FROM Kategoriler WHERE KategoriAdi = N'Eşofman')
    INSERT INTO Kategoriler (KategoriAdi) VALUES (N'Eşofman');
GO

-- RENKLER
IF OBJECT_ID('Renkler') IS NULL
    CREATE TABLE Renkler (
        RenkId  INT IDENTITY(1,1) PRIMARY KEY,
        RenkAdi NVARCHAR(50) NOT NULL UNIQUE
    );
GO
IF NOT EXISTS (SELECT 1 FROM Renkler)
    INSERT INTO Renkler (RenkAdi)
    VALUES (N'Kırmızı'), (N'Yeşil'), (N'Beyaz'), (N'Siyah');
GO

-- BEDENLER
IF OBJECT_ID('Bedenler') IS NULL
    CREATE TABLE Bedenler (
        BedenId  INT IDENTITY(1,1) PRIMARY KEY,
        BedenAdi NVARCHAR(20) NOT NULL UNIQUE
    );
GO
IF NOT EXISTS (SELECT 1 FROM Bedenler)
    INSERT INTO Bedenler (BedenAdi)
    VALUES (N'36-40'), (N'40-44'), (N'S'), (N'M'), (N'L');
GO

-- ÜRÜNLER
IF OBJECT_ID('Urunler') IS NULL
    CREATE TABLE Urunler (
        UrunId       INT IDENTITY(1,1) PRIMARY KEY,
        UrunKodu     VARCHAR(20)   NOT NULL UNIQUE,
        UrunAdi      NVARCHAR(100) NOT NULL,
        DuzineFiyati DECIMAL(10,2) NOT NULL CHECK (DuzineFiyati > 0),
        KategoriId   INT NOT NULL,
        CONSTRAINT FK_Urunler_Kategoriler
            FOREIGN KEY (KategoriId) REFERENCES Kategoriler(KategoriId)
    );
GO
IF NOT EXISTS (SELECT 1 FROM Urunler WHERE UrunKodu = 'CRP-001')
    INSERT INTO Urunler (UrunKodu, UrunAdi, DuzineFiyati, KategoriId)
    SELECT 'CRP-001', N'Pamuklu Soket Çorap', 240.00, KategoriId
    FROM Kategoriler WHERE KategoriAdi = N'Çorap';
IF NOT EXISTS (SELECT 1 FROM Urunler WHERE UrunKodu = 'ESF-001')
    INSERT INTO Urunler (UrunKodu, UrunAdi, DuzineFiyati, KategoriId)
    SELECT 'ESF-001', N'Kadın Eşofman Altı', 3000.00, KategoriId
    FROM Kategoriler WHERE KategoriAdi = N'Eşofman';
GO

SELECT u.UrunKodu, u.UrunAdi, u.DuzineFiyati, k.KategoriAdi
FROM Urunler u
JOIN Kategoriler k ON k.KategoriId = u.KategoriId;

-- ÜRÜN VARYANTLARI
IF OBJECT_ID('UrunVaryantlari') IS NULL
    CREATE TABLE UrunVaryantlari (
        VaryantId  INT IDENTITY(1,1) PRIMARY KEY,
        UrunId     INT NOT NULL,
        RenkId     INT NOT NULL,
        BedenId    INT NOT NULL,
        StokDuzine INT NOT NULL DEFAULT 0 CHECK (StokDuzine >= 0),
        CONSTRAINT FK_Varyant_Urunler  FOREIGN KEY (UrunId)  REFERENCES Urunler(UrunId),
        CONSTRAINT FK_Varyant_Renkler  FOREIGN KEY (RenkId)  REFERENCES Renkler(RenkId),
        CONSTRAINT FK_Varyant_Bedenler FOREIGN KEY (BedenId) REFERENCES Bedenler(BedenId),
        CONSTRAINT UQ_Varyant UNIQUE (UrunId, RenkId, BedenId)
    );
GO

IF NOT EXISTS (SELECT 1 FROM UrunVaryantlari)
    INSERT INTO UrunVaryantlari (UrunId, RenkId, BedenId, StokDuzine)
    SELECT u.UrunId, r.RenkId, b.BedenId, 50
    FROM Urunler u
    CROSS JOIN Renkler r
    CROSS JOIN Bedenler b
    WHERE u.UrunKodu = 'CRP-001'
      AND r.RenkAdi  IN (N'Siyah', N'Beyaz')
      AND b.BedenAdi IN (N'36-40', N'40-44');
GO
-- FİRMALAR
IF OBJECT_ID('Firmalar') IS NULL
    CREATE TABLE Firmalar(
        FirmaId INT IDENTITY(1,1) PRIMARY KEY,
        FirmaAdi NVARCHAR(100) NOT NULL UNIQUE,
        Telefon VARCHAR(20) NULL,
        BorcLimiti DECIMAL(12,2) NULL CHECK (BorcLimiti>=0)
    );
GO
IF NOT EXISTS(SELECT 1 FROM Firmalar)
    INSERT INTO Firmalar (FirmaAdi,Telefon,BorcLimiti)
    VALUES (N'Örnek Market', '0555 000 00 01', 50000),
           (N'Deneme Giyim', '0555 000 00 02', NULL);
GO

-- CARİ HAREKETLER
IF OBJECT_ID('CariHareketler') IS NULL
   CREATE TABLE CariHareketler (
        HareketId INT IDENTITY(1,1) PRIMARY KEY,
        FirmaId INT NOT NULL,
        Tutar DECIMAL(12,2) NOT NULL CHECK (Tutar <> 0),
        Aciklama NVARCHAR(200) NOT NULL,
        Tarih DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
        CONSTRAINT FK_Cari_Firmalar FOREIGN KEY (FirmaId) REFERENCES Firmalar(FirmaId)
    );

GO
IF NOT EXISTS (SELECT 1 FROM CariHareketler)
    INSERT INTO CariHareketler (FirmaId, Tutar, Aciklama)
    SELECT FirmaId, 5000, N'Ödeme' FROM Firmalar WHERE FirmaAdi = N'Örnek Market'
    UNION ALL
    SELECT FirmaId, -2000, N'Mal alımı' FROM Firmalar WHERE FirmaAdi = N'Deneme Giyim';
GO

-- SİPARİŞLER
IF OBJECT_ID('Siparisler') IS NULL
    CREATE TABLE Siparisler (
        SiparisId INT IDENTITY(1,1) PRIMARY KEY,
        FirmaId   INT NOT NULL,
        Tarih     DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
        Durum     NVARCHAR(20) NOT NULL DEFAULT N'Yeni'
                  CHECK (Durum IN (N'Yeni', N'Hazırlanıyor', N'Teslim edildi', N'İptal')),
        CONSTRAINT FK_Siparis_Firmalar FOREIGN KEY (FirmaId) REFERENCES Firmalar(FirmaId)
    );
GO

-- SİPARİŞ KALEMLERİ
IF OBJECT_ID('SiparisKalemleri') IS NULL
    CREATE TABLE SiparisKalemleri (
        KalemId      INT IDENTITY(1,1) PRIMARY KEY,
        SiparisId    INT NOT NULL,
        VaryantId    INT NOT NULL,
        Duzine       INT NOT NULL CHECK (Duzine > 0),
        DuzineFiyati DECIMAL(10,2) NOT NULL CHECK (DuzineFiyati > 0),
        Tutar        AS (Duzine * DuzineFiyati),
        CONSTRAINT FK_Kalem_Siparisler FOREIGN KEY (SiparisId) REFERENCES Siparisler(SiparisId),
        CONSTRAINT FK_Kalem_Varyant    FOREIGN KEY (VaryantId) REFERENCES UrunVaryantlari(VaryantId),
        CONSTRAINT UQ_Kalem UNIQUE (SiparisId, VaryantId)
    );
GO

SELECT u.UrunAdi, r.RenkAdi, b.BedenAdi, v.StokDuzine
FROM UrunVaryantlari v
JOIN Urunler u ON u.UrunId = v.UrunId
JOIN Renkler r ON r.RenkId = v.RenkId
JOIN Bedenler b ON b.BedenId = v.BedenId
WHERE r.RenkAdi = N'Siyah';

SELECT f.FirmaAdi, ISNULL(SUM(c.Tutar), 0) AS Bakiye
FROM Firmalar f
LEFT JOIN CariHareketler c ON c.FirmaId = f.FirmaId
GROUP BY f.FirmaAdi;

-- KULLANICILAR
IF OBJECT_ID('Kullanicilar') IS NULL
    CREATE TABLE Kullanicilar (
        KullaniciId INT IDENTITY(1,1) PRIMARY KEY,
        Eposta      VARCHAR(150)  NOT NULL UNIQUE,
        SifreHash   VARCHAR(200)  NOT NULL,
        Rol         VARCHAR(10)   NOT NULL,
        FirmaId     INT NULL,
        CONSTRAINT FK_Kullanici_Firmalar FOREIGN KEY (FirmaId) REFERENCES Firmalar(FirmaId),
        CONSTRAINT CK_Kullanici_Rol CHECK (
            (Rol = 'Yonetici' AND FirmaId IS NULL) OR
            (Rol = 'Firma'    AND FirmaId IS NOT NULL))
    );
GO

-- ÜRÜN RESİMLERİ
IF OBJECT_ID('UrunResimleri') IS NULL
    CREATE TABLE UrunResimleri (
        ResimId    INT IDENTITY(1,1) PRIMARY KEY,
        UrunId     INT NOT NULL,
        Resim      VARBINARY(MAX) NOT NULL,
        IcerikTipi VARCHAR(30) NOT NULL,
        CONSTRAINT FK_Resim_Urunler FOREIGN KEY (UrunId) REFERENCES Urunler(UrunId)
    );
GO

-- İSTEKLER
IF OBJECT_ID('DuzineIstekleri') IS NULL
    CREATE TABLE DuzineIstekleri (
        IstekId   INT IDENTITY(1,1) PRIMARY KEY,
        FirmaId   INT NOT NULL,
        VaryantId INT NOT NULL,
        Duzine    INT NOT NULL CHECK (Duzine > 0),
        Tarih     DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
        Durum     NVARCHAR(20) NOT NULL DEFAULT N'Bekliyor'
                  CHECK (Durum IN (N'Bekliyor', N'Onaylandı', N'Reddedildi')),
        CONSTRAINT FK_Istek_Firmalar FOREIGN KEY (FirmaId) REFERENCES Firmalar(FirmaId),
        CONSTRAINT FK_Istek_Varyant  FOREIGN KEY (VaryantId) REFERENCES UrunVaryantlari(VaryantId)
    );
GO
 
 -- EŞOFMAN VARYANTLARI (stokta yok)
IF NOT EXISTS (SELECT 1 FROM UrunVaryantlari v
               JOIN Urunler u ON u.UrunId = v.UrunId
               WHERE u.UrunKodu = 'ESF-001')
    INSERT INTO UrunVaryantlari (UrunId, RenkId, BedenId, StokDuzine)
    SELECT u.UrunId, r.RenkId, b.BedenId, 0
    FROM Urunler u
    CROSS JOIN Renkler r
    CROSS JOIN Bedenler b
    WHERE u.UrunKodu = 'ESF-001'
      AND r.RenkAdi = N'Siyah'
      AND b.BedenAdi IN (N'S', N'M', N'L');
GO
 