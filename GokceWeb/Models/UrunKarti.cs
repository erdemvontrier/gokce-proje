namespace GokceWeb.Models;

public class UrunKarti
{
    public int UrunId { get; set; }
    public string UrunKodu { get; set; } = "";
    public string UrunAdi { get; set; } = "";
    public string KategoriAdi { get; set; } = "";
    public decimal DuzineFiyati { get; set; }
    public int ToplamStok { get; set; }
    public int? ResimId { get; set; }
    public bool Aktif { get; set; } = true;
}