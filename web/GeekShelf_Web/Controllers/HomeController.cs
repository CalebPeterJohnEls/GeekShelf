using Microsoft.AspNetCore.Mvc;
using GeekShelf_Web.Models;
using GeekShelf_Web.Services;
using System.Diagnostics;
namespace GeekShelf_Web.Controllers;
public class HomeController : Controller
{
    public IActionResult Index() => View();
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
