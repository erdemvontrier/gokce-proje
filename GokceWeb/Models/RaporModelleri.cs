namespace GokceWeb.Models;

public class RaporSayfasi
{
    public int YeniSiparisSayisi { get; set; }
    public decimal ToplamAlacak { get; set; }
    public decimal BuAyCiro { get; set; }
    public int KritikStokSayisi { get; set; }

    public List<EnCokSatanSatiri> EnCokSatanlar { get; set; } = [];
    public List<AylikSatisSatiri> AylikSatislar { get; set; } = [];
    public List<StokDurumSatiri> KritikStoklar { get; set; } = [];
    public List<FirmaAlisSatiri> FirmaAlislari { get; set; } = [];
    public List<SiparisOzeti> SonSiparisler { get; set; } = [];
}

public class EnCokSatanSatiri
{
    public long Sira { get; set; }
    public string UrunAdi { get; set; } = "";
    public string RenkAdi { get; set; } = "";
    public string BedenAdi { get; set; } = "";
    public int SatilanDuzine { get; set; }
    public decimal Ciro { get; set; }
}

public class AylikSatisSatiri
{
    public int Yil { get; set; }
    public int Ay { get; set; }
    public int SiparisSayisi { get; set; }
    public decimal Ciro { get; set; }
}

public class StokDurumSatiri
{
    public int UrunId { get; set; }
    public string UrunAdi { get; set; } = "";
    public string RenkAdi { get; set; } = "";
    public string BedenAdi { get; set; } = "";
    public int StokDuzine { get; set; }
    public string StokDurumu { get; set; } = "";
}

public class FirmaAlisSatiri
{
    public int FirmaId { get; set; }
    public string FirmaAdi { get; set; } = "";
    public decimal ToplamAlis { get; set; }
}