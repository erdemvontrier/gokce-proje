namespace GokceWeb.Models;

public class UrunDetay
{
    public int UrunId { get; set; }
    public string UrunKodu { get; set; } = "";
    public string UrunAdi { get; set; } = "";
    public string KategoriAdi { get; set; } = "";
    public decimal DuzineFiyati { get; set; }
    public int? ResimId { get; set; }
    public List<VaryantSatiri> Varyantlar { get; set; } = [];
}

public class VaryantSatiri
{
    public int VaryantId { get; set; }
    public string RenkAdi { get; set; } = "";
    public string BedenAdi { get; set; } = "";
    public int StokDuzine { get; set; }
}