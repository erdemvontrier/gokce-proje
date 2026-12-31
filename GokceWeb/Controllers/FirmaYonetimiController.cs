using System.ComponentModel.DataAnnotations;
using Dapper;
using GokceWeb.Models;
using GokceWeb.Veri;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace GokceWeb.Controllers;

[Authorize(Roles = "Yonetici")]
public class FirmaYonetimiController : Controller
{
    private readonly string _baglanti;

    public FirmaYonetimiController(IConfiguration ayarlar)
    {
        _baglanti = ayarlar.GetConnectionString("GokceDb")!;
    }

    // Firma listesi, en borçlu en üstte
    public async Task<IActionResult> Index()
    {
        using var db = new SqlConnection(_baglanti);

        var firmalar = await db.QueryAsync<FirmaSatiri>("""
            SELECT b.FirmaId, b.FirmaAdi, f.YetkiliAdi, f.Telefon, f.Sehir, f.Ilce, b.BorcLimiti, b.Bakiye
            FROM vw_FirmaBakiye b
            JOIN Firmalar f ON f.FirmaId = b.FirmaId
            ORDER BY b.Bakiye
            """);

        return View(firmalar);
    }

    // Boş form (yeni firma) veya dolu form (düzenleme)
    public async Task<IActionResult> Form(int? id)
    {
        if (id == null) return View(new FirmaFormu());

        using var db = new SqlConnection(_baglanti);

        var form = await db.QuerySingleOrDefaultAsync<FirmaFormu>("""
            SELECT FirmaId, FirmaAdi, YetkiliAdi, Telefon, Sehir, Ilce, Adres, VergiNo,
                   REPLACE(CONVERT(VARCHAR(20), BorcLimiti), '.', ',') AS BorcLimiti
            FROM Firmalar
            WHERE FirmaId = @id
            """, new { id });

        if (form == null) return NotFound();
        return View(form);
    }

    [HttpPost]
    public async Task<IActionResult> Kaydet(FirmaFormu form)
    {
        // Limit boşsa NULL kalır: borç sınırı yok
        decimal? limit = null;
        if (!string.IsNullOrWhiteSpace(form.BorcLimiti))
        {
            if (Para.Coz(form.BorcLimiti, out var sayi)) limit = sayi;
            else ModelState.AddModelError("BorcLimiti", "Limiti 50000 veya 50000,50 biçiminde yazın.");
        }

        if (!ModelState.IsValid) return View("Form", form);

        using var db = new SqlConnection(_baglanti);

        try
        {
            if (form.FirmaId == 0)
            {
                form.FirmaId = await db.ExecuteScalarAsync<int>("""
                    INSERT INTO Firmalar (FirmaAdi, YetkiliAdi, Telefon, Sehir, Ilce, Adres, VergiNo, BorcLimiti)
                    OUTPUT INSERTED.FirmaId
                    VALUES (@FirmaAdi, @YetkiliAdi, @Telefon, @Sehir, @Ilce, @Adres, @VergiNo, @limit)
                    """, new { form.FirmaAdi, form.YetkiliAdi, form.Telefon, form.Sehir, form.Ilce, form.Adres, form.VergiNo, limit });
            }
            else
            {
                var degisen = await db.ExecuteAsync("""
                    UPDATE Firmalar
                    SET FirmaAdi = @FirmaAdi, YetkiliAdi = @YetkiliAdi, Telefon = @Telefon,
                        Sehir = @Sehir, Ilce = @Ilce, Adres = @Adres, VergiNo = @VergiNo,
                        BorcLimiti = @limit
                    WHERE FirmaId = @FirmaId
                    """, new { form.FirmaAdi, form.YetkiliAdi, form.Telefon, form.Sehir, form.Ilce, form.Adres, form.VergiNo, limit, form.FirmaId });

                if (degisen == 0) return NotFound();
            }
        }
        catch (SqlException hata) when (hata.Number is 2627 or 2601)
        {
            ModelState.AddModelError("FirmaAdi", "Bu adla kayıtlı bir firma var.");
            return View("Form", form);
        }

        TempData["Mesaj"] = $"{form.FirmaAdi} kaydedildi.";
        return RedirectToAction("Detay", new { id = form.FirmaId });
    }

    // Bir firmanın bakiyesi, hesapları ve hareketleri
    public async Task<IActionResult> Detay(int id)
    {
        using var db = new SqlConnection(_baglanti);

        var firma = await db.QuerySingleOrDefaultAsync<FirmaDetay>("""
            SELECT b.FirmaId, b.FirmaAdi, f.YetkiliAdi, f.Telefon, f.Sehir, f.Ilce, f.Adres, f.VergiNo, b.BorcLimiti, b.Bakiye
            FROM vw_FirmaBakiye b
            JOIN Firmalar f ON f.FirmaId = b.FirmaId
            WHERE b.FirmaId = @id
            """, new { id });

        if (firma == null) return NotFound();

        firma.Hesaplar = (await db.QueryAsync<FirmaHesabi>(
        "SELECT KullaniciId, Eposta FROM Kullanicilar WHERE FirmaId = @id ORDER BY Eposta", new { id })).ToList();

        firma.Hareketler = (await db.QueryAsync<CariHareket>("""
            SELECT TOP 50 Tarih, Aciklama, Tutar
            FROM CariHareketler
            WHERE FirmaId = @id
            ORDER BY HareketId DESC
            """, new { id })).ToList();

        return View(firma);
    }

    // Firmanın ödemesini hesaba artı olarak yazar
    [HttpPost]
    public async Task<IActionResult> OdemeEkle(int id, string? tutar, string? aciklama)
    {
        if (!Para.Coz(tutar, out var sayi) || sayi == 0)
        {
            TempData["Hata"] = "Ödemeyi 1500 veya 1500,50 biçiminde yazın.";
            return RedirectToAction("Detay", new { id });
        }

        aciklama = string.IsNullOrWhiteSpace(aciklama) ? "Ödeme" : aciklama.Trim();
        if (aciklama.Length > 200) aciklama = aciklama[..200];

        using var db = new SqlConnection(_baglanti);

        var eklenen = await db.ExecuteAsync("""
            INSERT INTO CariHareketler (FirmaId, Tutar, Aciklama)
            SELECT FirmaId, @sayi, @aciklama
            FROM Firmalar
            WHERE FirmaId = @id
            """, new { id, sayi, aciklama });

        if (eklenen == 0) return NotFound();

        TempData["Mesaj"] = $"{sayi:N2} TL ödeme kaydedildi.";
        return RedirectToAction("Detay", new { id });
    }

    // Firmaya siteye giriş hesabı açar
    [HttpPost]
    public async Task<IActionResult> HesapAc(int id, string? eposta, string? sifre)
    {
        eposta = eposta?.Trim().ToLowerInvariant() ?? "";

        if (eposta.Length > 150 || !eposta.All(char.IsAscii) || !new EmailAddressAttribute().IsValid(eposta))
        {
            TempData["Hata"] = "Geçerli bir e-posta adresi yazın.";
            return RedirectToAction("Detay", new { id });
        }

        if (string.IsNullOrWhiteSpace(sifre) || sifre.Length < 8)
        {
            TempData["Hata"] = "Şifre en az 8 karakter olmalı.";
            return RedirectToAction("Detay", new { id });
        }

        var hash = new PasswordHasher<string>().HashPassword("", sifre);

        using var db = new SqlConnection(_baglanti);

        try
        {
            var eklenen = await db.ExecuteAsync("""
                INSERT INTO Kullanicilar (Eposta, SifreHash, Rol, FirmaId)
                SELECT @eposta, @hash, 'Firma', FirmaId
                FROM Firmalar
                WHERE FirmaId = @id
                """, new { id, eposta, hash });

            if (eklenen == 0) return NotFound();
            TempData["Mesaj"] = $"{eposta} artık giriş yapabilir.";
        }
        catch (SqlException hata) when (hata.Number is 2627 or 2601)
        {
            TempData["Hata"] = "Bu e-posta adresiyle açılmış bir hesap var.";
        }

        return RedirectToAction("Detay", new { id });
    }


    // Hesabın e-postasını ve istenirse şifresini değiştirir
    [HttpPost]
    public async Task<IActionResult> HesapGuncelle(int id, int kullaniciId, string? eposta, string? sifre)
    {
        eposta = eposta?.Trim().ToLowerInvariant() ?? "";

        if (eposta.Length > 150 || !eposta.All(char.IsAscii) || !new EmailAddressAttribute().IsValid(eposta))
        {
            TempData["Hata"] = "Geçerli bir e-posta adresi yazın.";
            return RedirectToAction("Detay", new { id });
        }

        // Şifre boşsa eskisi kalır
        string? hash = null;
        if (!string.IsNullOrEmpty(sifre))
        {
            if (string.IsNullOrWhiteSpace(sifre) || sifre.Length < 8)
            {
                TempData["Hata"] = "Şifre en az 8 karakter olmalı.";
                return RedirectToAction("Detay", new { id });
            }

            hash = new PasswordHasher<string>().HashPassword("", sifre);
        }

        using var db = new SqlConnection(_baglanti);

        try
        {
            var degisen = await db.ExecuteAsync("""
                UPDATE Kullanicilar
                SET Eposta = @eposta, SifreHash = ISNULL(@hash, SifreHash)
                WHERE KullaniciId = @kullaniciId AND FirmaId = @id
                """, new { id, kullaniciId, eposta, hash });

            if (degisen == 0) return NotFound();

            TempData["Mesaj"] = hash == null
                ? $"{eposta} kaydedildi. Şifre değişmedi."
                : $"{eposta} için yeni şifre kaydedildi.";
        }
        catch (SqlException hata) when (hata.Number is 2627 or 2601)
        {
            TempData["Hata"] = "Bu e-posta adresiyle açılmış bir hesap var.";
        }

        return RedirectToAction("Detay", new { id });
    }
}