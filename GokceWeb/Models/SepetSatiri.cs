namespace GokceWeb.Models;

public class SepetSatiri
{
    public int VaryantId { get; set; }
    public int UrunId { get; set; }
    public string UrunAdi { get; set; } = "";
    public string RenkAdi { get; set; } = "";
    public string BedenAdi { get; set; } = "";
    public int Duzine { get; set; }
    public int StokDuzine { get; set; }
    public decimal DuzineFiyati { get; set; }
    public decimal Tutar => Duzine * DuzineFiyati;
}