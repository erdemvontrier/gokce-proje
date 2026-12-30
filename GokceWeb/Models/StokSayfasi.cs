namespace GokceWeb.Models;

public class StokSayfasi
{
    public int UrunId { get; set; }
    public string UrunAdi { get; set; } = "";
    public List<VaryantSatiri> Varyantlar { get; set; } = [];
    public List<string> Renkler { get; set; } = [];
    public List<string> Bedenler { get; set; } = [];
}