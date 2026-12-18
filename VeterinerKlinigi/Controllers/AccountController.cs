using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

/// <summary>
/// Giriş, çıkış ve yetkisiz erişim sayfaları. Adresler Identity çerez
/// ayarlarının varsayılanlarıdır (/Account/Login, /Account/AccessDenied).
/// </summary>
public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _girisYoneticisi;
    private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;

    public AccountController(SignInManager<ApplicationUser> girisYoneticisi,
        UserManager<ApplicationUser> kullaniciYoneticisi)
    {
        _girisYoneticisi = girisYoneticisi;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    // GET: Account/Register
    [AllowAnonymous]
    public IActionResult Register() => View(new KayitViewModel());

    // POST: Account/Register  (yeni hesap her zaman "Uye" rolüyle açılır)
    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(KayitViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var eposta = model.Eposta.Trim();
        var kullanici = new ApplicationUser
        {
            UserName = eposta,
            Email = eposta,
            EmailConfirmed = true,
            Ad = model.Ad.Trim(),
            Soyad = model.Soyad.Trim()
        };

        var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Code.StartsWith("Duplicate")
                    ? "Bu e-posta adresiyle kayıtlı bir kullanıcı zaten var."
                    : hata.Description);
            return View(model);
        }

        await _kullaniciYoneticisi.AddToRoleAsync(kullanici, Roller.Uye);
        await _girisYoneticisi.SignInAsync(kullanici, isPersistent: false);
        TempData["Basari"] = "Kaydınız oluşturuldu. Şimdi evcil hayvanınızı ekleyebilirsiniz.";
        return RedirectToAction("Index", "EvcilHayvan");
    }

    // GET: Account/Login
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new GirisViewModel());
    }

    // POST: Account/Login
    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(GirisViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(model);

        // Art arda hatalı denemede hesap geçici olarak kilitlenir
        var sonuc = await _girisYoneticisi.PasswordSignInAsync(model.Eposta, model.Sifre,
            model.BeniHatirla, lockoutOnFailure: true);

        if (sonuc.Succeeded)
        {
            // Yalnızca site içi adrese dönülür (açık yönlendirme engellenir)
            if (Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);

            // Rolüne göre ilk sayfa: yönetici panele, veteriner randevu yönetimine, üye ana sayfaya
            var kullanici = await _kullaniciYoneticisi.FindByEmailAsync(model.Eposta);
            if (kullanici != null)
            {
                if (await _kullaniciYoneticisi.IsInRoleAsync(kullanici, Roller.Admin))
                    return RedirectToAction("Index", "Panel", new { area = "Admin" });
                if (await _kullaniciYoneticisi.IsInRoleAsync(kullanici, Roller.Veteriner))
                    return RedirectToAction("Yonetim", "Randevu");
            }
            return RedirectToAction("Index", "Home");
        }

        ModelState.AddModelError(string.Empty, sonuc.IsLockedOut
            ? "Çok fazla hatalı deneme. Lütfen birkaç dakika sonra tekrar deneyin."
            : "E-posta veya şifre hatalı.");
        return View(model);
    }

    // POST: Account/Logout
    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _girisYoneticisi.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // GET: Account/AccessDenied
    public IActionResult AccessDenied() => View();
}
