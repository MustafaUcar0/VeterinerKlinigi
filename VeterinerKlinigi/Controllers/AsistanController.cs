using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinigi.Controllers;

/// <summary>
/// MCP asistan sayfası: tarayıcıda çalışan bir MCP istemcisidir. Sitenin /mcp ucuna
/// (giriş yapmış kullanıcının çerezi ile) bağlanır, araçları listeler ve çağırır. Böylece MCP
/// sunucusu, harici bir istemci kurmadan da denenebilir.
/// </summary>
[Authorize]
public class AsistanController : Controller
{
    public IActionResult Index() => View();
}
