namespace GokceWeb.Models;

public class StokSayfasi
{
    public int UrunId { get; set; }
    public string UrunAdi { get; set; } = "";
    public List<VaryantSatiri> Varyantlar { get; set; } = [];
    public List<string> Renkler { get; set; } = [];
    public List<string> Bedenler { get; set; } = [];
    public List<StokHareketi> Hareketler { get; set; } = [];
}

public class StokHareketi
{
    public DateTime Tarih { get; set; }
    public string RenkAdi { get; set; } = "";
    public string BedenAdi { get; set; } = "";
    public int Degisim { get; set; }
    public string Aciklama { get; set; } = "";
}