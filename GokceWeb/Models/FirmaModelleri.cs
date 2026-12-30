using System.ComponentModel.DataAnnotations;

namespace GokceWeb.Models;

public class FirmaSatiri
{
    public int FirmaId { get; set; }
    public string FirmaAdi { get; set; } = "";
    public string? Telefon { get; set; }
    public decimal? BorcLimiti { get; set; }
    public decimal Bakiye { get; set; }
}

public class FirmaFormu
{
    public int FirmaId { get; set; }

    [Required(ErrorMessage = "Firma adını yazın.")]
    [StringLength(100, ErrorMessage = "Firma adı en çok 100 karakter olabilir.")]
    public string FirmaAdi { get; set; } = "";

    [StringLength(20, ErrorMessage = "Telefon en çok 20 karakter olabilir.")]
    public string? Telefon { get; set; }

    public string? BorcLimiti { get; set; }
}

public class FirmaDetay : FirmaSatiri
{
    public List<FirmaHesabi> Hesaplar { get; set; } = [];
    public List<CariHareket> Hareketler { get; set; } = [];
}

public class FirmaHesabi
{
    public int KullaniciId { get; set; }
    public string Eposta { get; set; } = "";
}