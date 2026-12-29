using GokceWeb.Veri;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(o =>
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Hesap/Giris";
        o.AccessDeniedPath = "/Hesap/Giris";
        o.Cookie.Name = "GokceWebOturum";
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await IlkKullanicilar.EkleAsync(app.Configuration);
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Urunler}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();