using Microsoft.AspNetCore.Mvc;
using GeekShelf_Web.Models;
using GeekShelf_Web.Services;
using System.Diagnostics;
namespace GeekShelf_Web.Controllers;
public class HomeController(ApiService api) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await api.IsAvailableAsync(cancellationToken));
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
