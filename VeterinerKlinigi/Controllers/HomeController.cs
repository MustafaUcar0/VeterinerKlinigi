using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    // Klinik hakkında bilgi ve çalışma saatleri
    public IActionResult Hakkimizda()
    {
        return View();
    }

    // UseStatusCodePagesWithReExecute tarafından çağrılır (404, 403 vb.)
    public IActionResult Durum(int kod)
    {
        ViewData["Kod"] = kod;
        ViewData["Mesaj"] = kod switch
        {
            404 => "Aradığınız sayfa bulunamadı.",
            403 => "Bu sayfaya erişim yetkiniz yok.",
            401 => "Bu sayfayı görmek için giriş yapmalısınız.",
            _ => "İsteğiniz işlenirken bir sorun oluştu."
        };
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
