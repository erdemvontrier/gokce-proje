using Dapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;

namespace GokceWeb.Veri;

public static class IlkKullanicilar
{
    // Kullanıcı tablosu boşsa iki deneme hesabı oluşturur
    public static async Task EkleAsync(IConfiguration ayarlar)
    {
        using var db = new SqlConnection(ayarlar.GetConnectionString("GokceDb"));

        var sayi = await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Kullanicilar");
        if (sayi > 0) return;

        var yoneticiSifre = ayarlar["IlkHesaplar:YoneticiSifre"];
        var firmaSifre = ayarlar["IlkHesaplar:FirmaSifre"];

        if (string.IsNullOrWhiteSpace(yoneticiSifre) || string.IsNullOrWhiteSpace(firmaSifre))
            throw new InvalidOperationException("secrets.json içinde IlkHesaplar şifrelerini yazın.");

        var hasher = new PasswordHasher<string>();

        await db.ExecuteAsync("""
            INSERT INTO Kullanicilar (Eposta, SifreHash, Rol, FirmaId)
            VALUES (@eposta, @hash, 'Yonetici', NULL)
            """, new { eposta = "admin@ornek.com", hash = hasher.HashPassword("", yoneticiSifre) });

        await db.ExecuteAsync("""
            INSERT INTO Kullanicilar (Eposta, SifreHash, Rol, FirmaId)
            SELECT @eposta, @hash, 'Firma', FirmaId
            FROM Firmalar WHERE FirmaAdi = N'Örnek Market'
            """, new { eposta = "market@ornek.com", hash = hasher.HashPassword("", firmaSifre) });
    }
}