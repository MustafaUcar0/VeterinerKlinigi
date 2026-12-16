using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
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

    public AccountController(SignInManager<ApplicationUser> girisYoneticisi)
    {
        _girisYoneticisi = girisYoneticisi;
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
            return Url.IsLocalUrl(returnUrl)
                ? LocalRedirect(returnUrl)
                : RedirectToAction("Index", "Home");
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
