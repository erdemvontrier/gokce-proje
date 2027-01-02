USE GokceDb;
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;

-- 1) Eski deneme kayıtlarını temizle (Yönetici hesabı korunur)
DELETE FROM SepetKalemleri;
DELETE FROM DuzineIstekleri;
DELETE FROM SiparisKalemleri;
DELETE FROM Siparisler;
IF OBJECT_ID('StokHareketleri') IS NOT NULL
    DELETE FROM StokHareketleri;
DELETE FROM CariHareketler;
DELETE FROM UrunResimleri;
DELETE FROM UrunVaryantlari;
DELETE FROM Urunler;
DELETE FROM Kullanicilar WHERE Rol = 'Firma';
DELETE FROM Firmalar;

-- 2) Kategoriler, Renkler, Bedenler
INSERT INTO Kategoriler (KategoriAdi)
SELECT v.Ad FROM (VALUES
    (N'Çorap'),
    (N'Eşofman'),
    (N'Erkek İç Giyim'),
    (N'Pijama'),
    (N'Tişört & Sweatshirt'),
    (N'Aksesuar')
) v(Ad)
WHERE NOT EXISTS (SELECT 1 FROM Kategoriler k WHERE k.KategoriAdi = v.Ad);

INSERT INTO Renkler (RenkAdi)
SELECT v.Ad FROM (VALUES
    (N'Siyah'), (N'Beyaz'), (N'Lacivert'), (N'Gri'),
    (N'Antrasit'), (N'Bordo'), (N'Haki'), (N'Bej'), (N'Füme')
) v(Ad)
WHERE NOT EXISTS (SELECT 1 FROM Renkler r WHERE r.RenkAdi = v.Ad);

INSERT INTO Bedenler (BedenAdi)
SELECT v.Ad FROM (VALUES
    (N'36-40'), (N'40-44'), (N'41-45'),
    (N'S'), (N'M'), (N'L'), (N'XL'), (N'XXL'),
    (N'6-8 Yaş'), (N'9-11 Yaş'), (N'Standart')
) v(Ad)
WHERE NOT EXISTS (SELECT 1 FROM Bedenler b WHERE b.BedenAdi = v.Ad);

-- 3) 24 Ürün
INSERT INTO Urunler (UrunKodu, UrunAdi, DuzineFiyati, KategoriId, Aktif)
SELECT x.Kod, x.Ad, x.Fiyat, k.KategoriId, 1
FROM (VALUES
    -- Çorap (6)
    ('CRP-001', N'Pamuklu Soket Çorap',                 240.00, N'Çorap'),
    ('CRP-002', N'Bambu Erkek Patik Çorap',             285.00, N'Çorap'),
    ('CRP-003', N'Kışlık Havlu Spor Çorap',             340.00, N'Çorap'),
    ('CRP-004', N'Klasik İnce Takım Elbise Çorabı',     260.00, N'Çorap'),
    ('CRP-005', N'Babet Görünmez Çorap',                220.00, N'Çorap'),
    ('CRP-006', N'Termal Yün Kışlık Çorap',             390.00, N'Çorap'),
    -- Eşofman (5)
    ('ESF-001', N'Üç İplik Erkek Eşofman Altı',        3200.00, N'Eşofman'),
    ('ESF-002', N'İki İplik Pamuklu Eşofman Altı',     2650.00, N'Eşofman'),
    ('ESF-003', N'Şardonlu Kışlık Eşofman Takımı',     5400.00, N'Eşofman'),
    ('ESF-004', N'Fermuarlı Cep Detaylı Eşofman Altı', 2950.00, N'Eşofman'),
    ('ESF-005', N'Çocuk Pamuklu Eşofman Takımı',       3100.00, N'Eşofman'),
    -- Erkek İç Giyim (4)
    ('EIG-001', N'Penye Ribana Erkek Atlet',            960.00, N'Erkek İç Giyim'),
    ('EIG-002', N'Likralı Pamuklu Erkek Boxer',        1140.00, N'Erkek İç Giyim'),
    ('EIG-003', N'Sıfır Yaka Kısa Kol Erkek Fanila',   1080.00, N'Erkek İç Giyim'),
    ('EIG-004', N'Termal Uzun Kol Erkek İçlik Takımı', 2400.00, N'Erkek İç Giyim'),
    -- Pijama (3)
    ('PJM-001', N'Kareli Pamuklu Erkek Pijama Takımı', 4200.00, N'Pijama'),
    ('PJM-002', N'İki İplik Kışlık Pijama Takımı',     4600.00, N'Pijama'),
    ('PJM-003', N'Yazlık Kısa Kol Şortlu Pijama Takımı',3450.00, N'Pijama'),
    -- Tişört & Sweatshirt (4)
    ('TSH-001', N'Süprem Bisiklet Yaka Temel Tişört',  1680.00, N'Tişört & Sweatshirt'),
    ('TSH-002', N'Polo Yaka Pike Erkek Tişört',        2350.00, N'Tişört & Sweatshirt'),
    ('SWT-001', N'Kapüşonlu Üç İplik Kanguru Sweatshirt',3900.00,N'Tişört & Sweatshirt'),
    ('SWT-002', N'Bisiklet Yaka Oversize Sweatshirt',  3500.00, N'Tişört & Sweatshirt'),
    -- Aksesuar (2)
    ('AKS-001', N'Triko Örgü Kışlık Bere',              900.00, N'Aksesuar'),
    ('AKS-002', N'Polar Astarlı Kışlık Eldiven',       1050.00, N'Aksesuar')
) x(Kod, Ad, Fiyat, Kat)
JOIN Kategoriler k ON k.KategoriAdi = x.Kat;

-- 4) 72 Ürün Varyantı (bol stok, kritik stok ve tükenmiş örnekler)
INSERT INTO UrunVaryantlari (UrunId, RenkId, BedenId, StokDuzine)
SELECT u.UrunId, r.RenkId, b.BedenId, x.Stok
FROM (VALUES
    -- Çoraplar
    ('CRP-001', N'Siyah',    N'36-40', 80), ('CRP-001', N'Siyah',    N'40-44', 65), ('CRP-001', N'Beyaz',    N'40-44',  6),
    ('CRP-002', N'Siyah',    N'41-45', 45), ('CRP-002', N'Lacivert', N'41-45', 30), ('CRP-002', N'Gri',      N'41-45',  0),
    ('CRP-003', N'Antrasit', N'40-44', 40), ('CRP-003', N'Haki',     N'40-44',  5), ('CRP-003', N'Bordo',    N'36-40', 25),
    ('CRP-004', N'Siyah',    N'41-45', 90), ('CRP-004', N'Lacivert', N'41-45', 55), ('CRP-004', N'Füme',     N'41-45', 35),
    ('CRP-005', N'Beyaz',    N'36-40', 60), ('CRP-005', N'Siyah',    N'36-40', 50), ('CRP-005', N'Bej',      N'36-40',  7),
    ('CRP-006', N'Antrasit', N'41-45', 32), ('CRP-006', N'Haki',     N'41-45', 28), ('CRP-006', N'Siyah',    N'40-44',  0),
    -- Eşofmanlar
    ('ESF-001', N'Siyah',    N'M',     24), ('ESF-001', N'Siyah',    N'L',     18), ('ESF-001', N'Siyah',    N'XL',     0),
    ('ESF-002', N'Lacivert', N'S',     20), ('ESF-002', N'Lacivert', N'M',     22), ('ESF-002', N'Gri',      N'L',      4),
    ('ESF-003', N'Antrasit', N'M',     16), ('ESF-003', N'Antrasit', N'L',     14), ('ESF-003', N'Siyah',    N'XL',    12),
    ('ESF-004', N'Füme',     N'M',     26), ('ESF-004', N'Siyah',    N'L',     30), ('ESF-004', N'Lacivert', N'XL',     8),
    ('ESF-005', N'Lacivert', N'6-8 Yaş',25),('ESF-005', N'Gri',      N'9-11 Yaş',20),('ESF-005', N'Siyah',   N'9-11 Yaş',3),
    -- Erkek İç Giyim
    ('EIG-001', N'Beyaz',    N'M',     70), ('EIG-001', N'Beyaz',    N'L',     60), ('EIG-001', N'Beyaz',    N'XL',    35),
    ('EIG-002', N'Siyah',    N'M',     55), ('EIG-002', N'Siyah',    N'L',     40), ('EIG-002', N'Lacivert', N'XL',     8),
    ('EIG-003', N'Beyaz',    N'M',     48), ('EIG-003', N'Beyaz',    N'L',     42), ('EIG-003', N'Gri',      N'XL',    22),
    ('EIG-004', N'Siyah',    N'M',     18), ('EIG-004', N'Antrasit', N'L',     15), ('EIG-004', N'Siyah',    N'XL',     0),
    -- Pijamalar
    ('PJM-001', N'Lacivert', N'M',     14), ('PJM-001', N'Lacivert', N'L',     12), ('PJM-001', N'Bordo',    N'XL',     0),
    ('PJM-002', N'Füme',     N'M',     18), ('PJM-002', N'Lacivert', N'L',     16), ('PJM-002', N'Gri',      N'XXL',    6),
    ('PJM-003', N'Gri',      N'M',     24), ('PJM-003', N'Lacivert', N'L',     20), ('PJM-003', N'Bej',      N'XL',    15),
    -- Tişört & Sweatshirt
    ('TSH-001', N'Beyaz',    N'M',     60), ('TSH-001', N'Siyah',    N'L',     55), ('TSH-001', N'Bej',      N'XL',    30),
    ('TSH-002', N'Lacivert', N'M',     34), ('TSH-002', N'Bordo',    N'L',     28), ('TSH-002', N'Haki',     N'XL',     5),
    ('SWT-001', N'Siyah',    N'M',     22), ('SWT-001', N'Antrasit', N'L',     19), ('SWT-001', N'Haki',     N'XL',     0),
    ('SWT-002', N'Gri',      N'S',     25), ('SWT-002', N'Bej',      N'M',     28), ('SWT-002', N'Siyah',    N'L',     20),
    -- Aksesuar
    ('AKS-001', N'Siyah',    N'Standart',50),('AKS-001', N'Antrasit',N'Standart',35),('AKS-001', N'Haki',     N'Standart',9),
    ('AKS-002', N'Siyah',    N'Standart',40),('AKS-002', N'Lacivert',N'Standart',25),('AKS-002', N'Füme',     N'Standart',0)
) x(Kod, Renk, Beden, Stok)
JOIN Urunler u  ON u.UrunKodu = x.Kod
JOIN Renkler r  ON r.RenkAdi  = x.Renk
JOIN Bedenler b ON b.BedenAdi = x.Beden;

-- 5) 48 Firma (24 Bursa + 24 Çevre İller)
DECLARE @Veri TABLE (
    FirmaAdi   NVARCHAR(100),
    YetkiliAdi NVARCHAR(100),
    Telefon    VARCHAR(20),
    Sehir      NVARCHAR(50),
    Ilce       NVARCHAR(50),
    Adres      NVARCHAR(300),
    VergiNo    VARCHAR(20),
    BorcLimiti DECIMAL(12,2),
    Eposta     VARCHAR(150),
    Bakiye     DECIMAL(12,2)
);

INSERT INTO @Veri VALUES
-- BURSA (24 Firma)
(N'Uludağ Toptan Giyim',        N'Ahmet Kaya',      '0532 211 10 01', N'Bursa',          N'Osmangazi',        N'Atatürk Cad. No:42 Kat:2',              '1010000001', 120000, 'uludag@ornek.com',      -28500),
(N'Koza Tekstil Pazarlama',     N'Mehmet Demir',    '0532 211 10 02', N'Bursa',          N'Osmangazi',        N'Uzun Çarşı No:18',                      '1010000002', 150000, 'koza@ornek.com',        -41200),
(N'Hanlar Bölgesi Tuhafiye',    N'Mustafa Çelik',   '0532 211 10 03', N'Bursa',          N'Osmangazi',        N'Kapalı Çarşı 3. Sokak No:9',            '1010000003',  80000, 'hanlar@ornek.com',      -12400),
(N'Muradiye Giyim Merkezi',     N'Hasan Yılmaz',    '0532 211 10 04', N'Bursa',          N'Osmangazi',        N'Altıparmak Cad. No:65',                 '1010000004',  90000, 'muradiye@ornek.com',      5000),
(N'Çekirge Konfeksiyon',        N'İbrahim Aydın',   '0532 211 10 05', N'Bursa',          N'Osmangazi',        N'Çekirge Cad. No:112',                   '1010000005',  75000, 'cekirge@ornek.com',      -9800),
(N'Beşevler Toptan Tekstil',    N'Ali Şahin',       '0532 211 10 06', N'Bursa',          N'Nilüfer',          N'Yıldırım Cad. No:34 Beşevler',          '1010000006', 100000, 'besevler@ornek.com',    -22000),
(N'Özlüce Giyim Mağazaları',    N'Hüseyin Arslan',  '0532 211 10 07', N'Bursa',          N'Nilüfer',          N'Ahmet Taner Kışlalı Bulv. No:21',       '1010000007', 110000, 'ozluce@ornek.com',      -15600),
(N'Görükle Çarşı Giyim',        N'Ömer Koç',        '0532 211 10 08', N'Bursa',          N'Nilüfer',          N'Atatürk Bulv. No:78 Görükle',           '1010000008',  60000, 'gorukle@ornek.com',          0),
(N'İhsaniye Tekstil Dağıtım',   N'Osman Öztürk',    '0532 211 10 09', N'Bursa',          N'Nilüfer',          N'Fatih Sultan Mehmet Bulv. No:54',       '1010000009',  NULL,  'ihsaniye@ornek.com',    -34000),
(N'Setbaşı Giyim Pazarı',       N'Yusuf Yıldız',    '0532 211 10 10', N'Bursa',          N'Yıldırım',         N'Namazgah Cad. No:27',                   '1010000010',  85000, 'setbasi@ornek.com',     -19200),
(N'Vişne Ticaret Tekstil',      N'Murat Doğan',     '0532 211 10 11', N'Bursa',          N'Yıldırım',         N'Vişne Cad. No:104',                     '1010000011', 200000, 'visne@ornek.com',       -56000),
(N'Yeşilyayla Toptan Çorap',    N'Kemal Kılıç',     '0532 211 10 12', N'Bursa',          N'Yıldırım',         N'Teyyareci Mehmet Ali Cad. No:49',       '1010000012',  70000, 'yesilyayla@ornek.com',   -8500),
(N'Oylat Tekstil ve Giyim',     N'Süleyman Aslan',  '0532 211 10 13', N'Bursa',          N'İnegöl',           N'Atatürk Bulv. No:88',                   '1010000013',  95000, 'oylat@ornek.com',       -17500),
(N'Alanyurt Çarşı Mağazası',    N'Ramazan Çetin',   '0532 211 10 14', N'Bursa',          N'İnegöl',           N'Alanyurt Yolu Cad. No:16',              '1010000014',  65000, 'alanyurt@ornek.com',      3200),
(N'Cerrah Toptan Konfeksiyon',  N'İsmail Kara',     '0532 211 10 15', N'Bursa',          N'İnegöl',           N'Cuma Mah. Çarşı Sok. No:12',            '1010000015',  80000, 'cerrah@ornek.com',      -11000),
(N'Körfez Giyim Pazarı',        N'Halil Kurt',      '0532 211 10 16', N'Bursa',          N'Gemlik',           N'İstiklal Cad. No:53',                   '1010000016',  70000, 'korfez@ornek.com',      -14300),
(N'Umurbey Tekstil Ticaret',    N'Recep Özkan',     '0532 211 10 17', N'Bursa',          N'Gemlik',           N'Orhangazi Cad. No:29',                  '1010000017',  55000, 'umurbey@ornek.com',          0),
(N'Tirilye Giyim Evi',          N'Serkan Polat',    '0532 211 10 18', N'Bursa',          N'Mudanya',          N'Bursa Asfaltı Cad. No:61',              '1010000018',  60000, 'tirilye@ornek.com',      -6400),
(N'Kirmasti Toptan Giyim',      N'Burak Şimşek',    '0532 211 10 19', N'Bursa',          N'Mustafakemalpaşa', N'Bursa Cad. No:39',                      '1010000019',  75000, 'kirmasti@ornek.com',    -13800),
(N'Uluabat Tekstil Pazarı',     N'Emre Yüksel',     '0532 211 10 20', N'Bursa',          N'Karacabey',        N'Gazi Mah. Bursa Cad. No:24',            '1010000020',  65000, 'uluabat@ornek.com',      -9100),
(N'Orhangazi Çarşı Tekstil',    N'Volkan Aksoy',    '0532 211 10 21', N'Bursa',          N'Orhangazi',        N'Yalova Cad. No:45',                     '1010000021',  50000, 'orhangazi@ornek.com',    -4500),
(N'Gürsu Toptan Giyim',         N'Tuncay Korkmaz',  '0532 211 10 22', N'Bursa',          N'Gürsu',            N'Zafer Cad. No:19',                      '1010000022',  60000, 'gursu@ornek.com',       -10200),
(N'Kestel Konfeksiyon Merkezi', N'Gökhan Acar',     '0532 211 10 23', N'Bursa',          N'Kestel',           N'Ankara Cad. No:72',                     '1010000023',  70000, 'kestel@ornek.com',       -7600),
(N'İznik Kale Tuhafiye',        N'Selim Başaran',   '0532 211 10 24', N'Bursa',          N'İznik',            N'Kılıçaslan Cad. No:33',                 '1010000024',  45000, 'iznik@ornek.com',         2000),

-- ÇEVRE İLLER (12 İl x 2 = 24 Firma)
(N'Germiyan Giyim Pazarı',      N'Fatih Erdoğan',   '0533 311 20 01', N'Kütahya',        N'Merkez',           N'Cumhuriyet Cad. No:51',                 '2010000001',  70000, 'germiyan@ornek.com',    -16000),
(N'Tavşanlı Toptan Tekstil',    N'Metin Yavuz',     '0533 311 20 02', N'Kütahya',        N'Tavşanlı',         N'İstasyon Cad. No:22',                   '2010000002',  55000, 'tavsanli@ornek.com',     -8200),
(N'Porsuk Tekstil Dağıtım',     N'Kadir Bulut',     '0533 311 20 03', N'Eskişehir',      N'Odunpazarı',       N'Hamamyolu Cad. No:64',                  '2010000003', 100000, 'porsuk@ornek.com',      -24500),
(N'Tepebaşı Giyim Merkezi',     N'Cemal Güneş',     '0533 311 20 04', N'Eskişehir',      N'Tepebaşı',         N'İsmet İnönü 1 Cad. No:38',              '2010000004',  90000, 'tepebasi@ornek.com',    -11900),
(N'Karesi Toptan Konfeksiyon',  N'Orhan Taş',       '0533 311 20 05', N'Balıkesir',      N'Karesi',           N'Milli Kuvvetler Cad. No:47',            '2010000005',  85000, 'karesi@ornek.com',      -19000),
(N'Bandırma Liman Tekstil',     N'Levent Sönmez',   '0533 311 20 06', N'Balıkesir',      N'Bandırma',         N'İnönü Cad. No:31',                      '2010000006',  95000, 'bandirma@ornek.com',    -14800),
(N'Babadağ Tekstil Pazarlama',  N'Cengiz Çakır',    '0533 311 20 07', N'Denizli',        N'Merkezefendi',     N'Bayramyeri Meydanı No:15',              '2010000007', 130000, 'babadag@ornek.com',     -31000),
(N'Pamukkale Toptan Giyim',     N'Erkan Karaca',    '0533 311 20 08', N'Denizli',        N'Pamukkale',        N'Gazi Mustafa Kemal Bulv. No:92',        '2010000008',  80000, 'pamukkale@ornek.com',    -9500),
(N'Konuralp Giyim Mağazası',    N'Yalçın Özdemir',  '0533 311 20 09', N'Düzce',          N'Merkez',           N'İstanbul Cad. No:41',                   '2010000009',  65000, 'konuralp@ornek.com',     -7300),
(N'Akçakoca Çarşı Tekstil',     N'Erol Bayram',     '0533 311 20 10', N'Düzce',          N'Akçakoca',         N'Cumhuriyet Meydanı No:11',              '2010000010',  50000, 'akcakoca@ornek.com',         0),
(N'İzmit Körfez Konfeksiyon',   N'Sinan Tunç',      '0533 311 20 11', N'Kocaeli',        N'İzmit',            N'Fethiye Cad. No:28',                    '2010000011', 120000, 'izmit@ornek.com',       -27400),
(N'Gebze Sanayi Tekstil',       N'Hakan Uçar',      '0533 311 20 12', N'Kocaeli',        N'Gebze',            N'Yeni Bağdat Cad. No:115',               '2010000012',  NULL,  'gebze@ornek.com',       -38000),
(N'Adapazarı Çark Giyim',       N'Fikret Demirci',  '0533 311 20 13', N'Sakarya',        N'Adapazarı',        N'Çark Cad. No:74',                       '2010000013',  90000, 'adapazari@ornek.com',   -16200),
(N'Serdivan Toptan Tekstil',    N'Okan Yıldırım',   '0533 311 20 14', N'Sakarya',        N'Serdivan',         N'Bağlar Cad. No:58',                     '2010000014',  75000, 'serdivan@ornek.com',     -6800),
(N'Söğüt Giyim Pazarı',         N'Bekir Güler',     '0533 311 20 15', N'Bilecik',        N'Merkez',           N'Tevfikbey Cad. No:19',                  '2010000015',  55000, 'sogut@ornek.com',        -5400),
(N'Bozüyük Çarşı Konfeksiyon',  N'Nuri Alkan',      '0533 311 20 16', N'Bilecik',        N'Bozüyük',          N'İsmet İnönü Cad. No:63',                '2010000016',  65000, 'bozuyuk@ornek.com',     -11200),
(N'Uşak Dokuma ve Giyim',       N'Zafer Özer',      '0533 311 20 17', N'Uşak',           N'Merkez',           N'İsmetpaşa Cad. No:81',                  '2010000017',  80000, 'usak@ornek.com',        -13500),
(N'Banaz Toptan Tuhafiye',      N'Dursun Koçak',    '0533 311 20 18', N'Uşak',           N'Banaz',            N'Şehitler Cad. No:14',                   '2010000018',  45000, 'banaz@ornek.com',         1500),
(N'Karahisar Tekstil Merkezi',  N'Salih Bozkurt',   '0533 311 20 19', N'Afyonkarahisar', N'Merkez',           N'Ambaryolu Cad. No:36',                  '2010000019',  85000, 'karahisar@ornek.com',   -18700),
(N'Sandıklı Giyim Pazarı',      N'Yılmaz Keskin',   '0533 311 20 20', N'Afyonkarahisar', N'Sandıklı',         N'İstasyon Cad. No:25',                   '2010000020',  55000, 'sandikli@ornek.com',     -4900),
(N'Kemeraltı Toptan Giyim',     N'Kürşat Özcan',    '0533 311 20 21', N'İzmir',          N'Konak',            N'Anafartalar Cad. No:210 Kemeraltı',     '2010000021', 150000, 'kemeralti@ornek.com',   -44000),
(N'Bornova Tekstil Dağıtım',    N'Tolga Aktaş',     '0533 311 20 22', N'İzmir',          N'Bornova',          N'Mustafa Kemal Cad. No:49',              '2010000022', 110000, 'bornova@ornek.com',     -21500),
(N'Efeler Çarşı Konfeksiyon',   N'Aydın Karaman',   '0533 311 20 23', N'Aydın',          N'Efeler',           N'Adnan Menderes Bulv. No:67',            '2010000023',  85000, 'efeler@ornek.com',      -12800),
(N'Nazilli Toptan Tekstil',     N'Cihan Sezer',     '0533 311 20 24', N'Aydın',          N'Nazilli',          N'Uzun Çarşı No:52',                      '2010000024',  75000, 'nazilli@ornek.com',      -9200);

INSERT INTO Firmalar (FirmaAdi, YetkiliAdi, Telefon, Sehir, Ilce, Adres, VergiNo, BorcLimiti)
SELECT FirmaAdi, YetkiliAdi, Telefon, Sehir, Ilce, Adres, VergiNo, BorcLimiti
FROM @Veri;

-- 6) Tüm firmalara giriş hesabı aç (Şifre hepsi için: Firma.2026!)
DECLARE @SifreHash VARCHAR(200) = 'AQAAAAIAAYagAAAAELteaJTifhiKPdVKITY8cTBCuiJVUDhY8ky6nBDq7LH0Ac3++4zHiWq7sN37ZEwzrg==';

INSERT INTO Kullanicilar (Eposta, SifreHash, Rol, FirmaId, Aktif)
SELECT v.Eposta, @SifreHash, 'Firma', f.FirmaId, 1
FROM @Veri v
JOIN Firmalar f ON f.FirmaAdi = v.FirmaAdi;

-- 7) Örnek Cari Hareketler
INSERT INTO CariHareketler (FirmaId, Tutar, Aciklama)
SELECT f.FirmaId, v.Bakiye, CASE WHEN v.Bakiye < 0 THEN N'Devir bakiyesi' ELSE N'Peşin avans ödemesi' END
FROM @Veri v
JOIN Firmalar f ON f.FirmaAdi = v.FirmaAdi
WHERE v.Bakiye <> 0;

COMMIT TRANSACTION;
GO