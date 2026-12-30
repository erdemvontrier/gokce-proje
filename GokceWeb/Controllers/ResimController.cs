using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace GokceWeb.Controllers;

[Authorize]
public class ResimController : Controller
{
    private readonly string _baglanti;

    public ResimController(IConfiguration ayarlar)
    {
        _baglanti = ayarlar.GetConnectionString("GokceDb")!;
    }

    // Tarayıcı aynı fotoğrafı bir gün boyunca yeniden istemez
    [ResponseCache(Duration = 86400, Location = ResponseCacheLocation.Client)]
    public async Task<IActionResult> Goster(int id)
    {
        using var db = new SqlConnection(_baglanti);

        var r = await db.QuerySingleOrDefaultAsync<UrunResmi>(
            "SELECT Resim, IcerikTipi FROM UrunResimleri WHERE ResimId = @id", new { id });

        if (r == null) return NotFound();
        return File(r.Resim, r.IcerikTipi);
    }

    private class UrunResmi
    {
        public byte[] Resim { get; set; } = [];
        public string IcerikTipi { get; set; } = "";
    }
}