using System.ComponentModel.DataAnnotations;

namespace GokceWeb.Models;

public class GirisFormu
{
    [Required(ErrorMessage = "E-posta adresinizi yazın.")]
    public string Eposta { get; set; } = "";

    [Required(ErrorMessage = "Şifrenizi yazın.")]
    public string Sifre { get; set; } = "";
}

public class Kullanici
{
    public int KullaniciId { get; set; }
    public string SifreHash { get; set; } = "";
    public string Rol { get; set; } = "";
    public int? FirmaId { get; set; }
    public string? FirmaAdi { get; set; }
}