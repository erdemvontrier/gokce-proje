using System.ComponentModel.DataAnnotations;

namespace GokceWeb.Models;

public class UrunFormu
{
    public int UrunId { get; set; }

    [Required(ErrorMessage = "Ürün kodunu yazın.")]
    [StringLength(20, ErrorMessage = "Ürün kodu en çok 20 karakter olabilir.")]
    public string UrunKodu { get; set; } = "";

    [Required(ErrorMessage = "Ürün adını yazın.")]
    [StringLength(100, ErrorMessage = "Ürün adı en çok 100 karakter olabilir.")]
    public string UrunAdi { get; set; } = "";

    [Required(ErrorMessage = "Fiyatı yazın.")]
    [RegularExpression(@"^[0-9]{1,8}([.,][0-9]{1,2})?$", ErrorMessage = "Fiyatı 240 veya 240,50 biçiminde yazın.")]
    public string Fiyat { get; set; } = "";

    [Range(1, int.MaxValue, ErrorMessage = "Kategori seçin.")]
    public int KategoriId { get; set; }

    public IFormFile? Resim { get; set; }

    public int? ResimId { get; set; }
}

public class Kategori
{
    public int KategoriId { get; set; }
    public string KategoriAdi { get; set; } = "";
}