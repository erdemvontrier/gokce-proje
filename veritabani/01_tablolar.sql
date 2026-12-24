USE GokceDb;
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

SELECT u.UrunAdi, r.RenkAdi, b.BedenAdi, v.StokDuzine
FROM UrunVaryantlari v
JOIN Urunler u ON u.UrunId = v.UrunId
JOIN Renkler r ON r.RenkId = v.RenkId
JOIN Bedenler b ON b.BedenId = v.BedenId;
