using System.ComponentModel.DataAnnotations;

namespace GokceWeb.Models;

public class FirmaSatiri
{
    public int FirmaId { get; set; }
    public string FirmaAdi { get; set; } = "";
    public string? YetkiliAdi { get; set; }
    public string? Telefon { get; set; }
    public string? Sehir { get; set; }
    public string? Ilce { get; set; }
    public string? Adres { get; set; }
    public string? VergiNo { get; set; }
    public decimal? BorcLimiti { get; set; }
    public decimal Bakiye { get; set; }
}

public class FirmaFormu
{
    public int FirmaId { get; set; }

    [Required(ErrorMessage = "Firma adını yazın.")]
    [StringLength(100, ErrorMessage = "Firma adı en çok 100 karakter olabilir.")]
    public string FirmaAdi { get; set; } = "";

    [StringLength(100, ErrorMessage = "Yetkili adı en çok 100 karakter olabilir.")]
    public string? YetkiliAdi { get; set; }

    [StringLength(20, ErrorMessage = "Telefon en çok 20 karakter olabilir.")]
    public string? Telefon { get; set; }

    [StringLength(50, ErrorMessage = "Şehir en çok 50 karakter olabilir.")]
    public string? Sehir { get; set; }

    [StringLength(50, ErrorMessage = "İlçe en çok 50 karakter olabilir.")]
    public string? Ilce { get; set; }

    [StringLength(300, ErrorMessage = "Adres en çok 300 karakter olabilir.")]
    public string? Adres { get; set; }

    [StringLength(20, ErrorMessage = "Vergi no en çok 20 karakter olabilir.")]
    public string? VergiNo { get; set; }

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