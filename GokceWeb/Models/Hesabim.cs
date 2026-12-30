namespace GokceWeb.Models;

public class HesabimSayfasi
{
    public decimal Bakiye { get; set; }
    public decimal? BorcLimiti { get; set; }
    public List<SiparisOzeti> Siparisler { get; set; } = [];
    public List<CariHareket> Hareketler { get; set; } = [];
    public List<Istek> Istekler { get; set; } = [];
}

public class SiparisOzeti
{
    public int SiparisId { get; set; }
    public string FirmaAdi { get; set; } = "";
    public DateTime Tarih { get; set; }
    public string Durum { get; set; } = "";
    public int ToplamDuzine { get; set; }
    public decimal ToplamTutar { get; set; }
    public List<SiparisSatiri> Satirlar { get; set; } = [];
}

public class SiparisSatiri
{
    public string UrunAdi { get; set; } = "";
    public string RenkAdi { get; set; } = "";
    public string BedenAdi { get; set; } = "";
    public int Duzine { get; set; }
    public decimal DuzineFiyati { get; set; }
    public decimal Tutar { get; set; }
}

public class CariHareket
{
    public DateTime Tarih { get; set; }
    public string Aciklama { get; set; } = "";
    public decimal Tutar { get; set; }
}

public class Istek
{
    public int IstekId { get; set; }
    public int UrunId { get; set; }
    public int StokDuzine { get; set; }
    public string FirmaAdi { get; set; } = "";
    public string UrunAdi { get; set; } = "";
    public string RenkAdi { get; set; } = "";
    public string BedenAdi { get; set; } = "";
    public int Duzine { get; set; }
    public DateTime Tarih { get; set; }
    public string Durum { get; set; } = "";
}