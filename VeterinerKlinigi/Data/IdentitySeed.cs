using Microsoft.AspNetCore.Identity;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

/// <summary>Sistemdeki rol adları.</summary>
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";

    public static readonly string[] Hepsi = { Admin, Veteriner, Uye };
}

/// <summary>
/// Uygulama açılışında rolleri ve varsayılan admin hesabını oluşturur.
/// Admin e-postası/şifresi appsettings'teki "AdminHesabi" bölümünden okunur;
/// bulunamazsa ödev gereği varsayılan değerler kullanılır.
/// </summary>
public static class IdentitySeed
{
    // TODO: ogrencinumarasi kısmı gerçek öğrenci numarasıyla değiştirilecek
    private const string VarsayilanAdminEposta = "ogrencinumarasi@sakarya.edu.tr";
    private const string VarsayilanAdminSifre = "sau";

    public static async Task BaslatAsync(IServiceProvider services, IConfiguration config)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var rol in Roller.Hepsi)
        {
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));
        }

        var eposta = config["AdminHesabi:Eposta"] ?? VarsayilanAdminEposta;
        var sifre = config["AdminHesabi:Sifre"] ?? VarsayilanAdminSifre;

        var admin = await userManager.FindByEmailAsync(eposta);
        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = eposta,
                Email = eposta,
                EmailConfirmed = true,
                Ad = "Sistem",
                Soyad = "Yöneticisi"
            };
            var sonuc = await userManager.CreateAsync(admin, sifre);
            if (!sonuc.Succeeded)
                throw new InvalidOperationException("Admin hesabı oluşturulamadı: " +
                    string.Join(", ", sonuc.Errors.Select(e => e.Description)));
        }

        if (!await userManager.IsInRoleAsync(admin, Roller.Admin))
            await userManager.AddToRoleAsync(admin, Roller.Admin);
    }
}
