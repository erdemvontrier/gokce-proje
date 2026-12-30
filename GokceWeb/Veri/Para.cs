using System.Globalization;
using System.Text.RegularExpressions;

namespace GokceWeb.Veri;

public static class Para
{
    
    public static bool Coz(string? yazi, out decimal tutar)
    {
        tutar = 0;
        yazi = yazi?.Trim() ?? "";

        if (!Regex.IsMatch(yazi, @"^[0-9]{1,8}([.,][0-9]{1,2})?$")) return false;

        tutar = decimal.Parse(yazi.Replace(',', '.'), CultureInfo.InvariantCulture);
        return true;
    }
}