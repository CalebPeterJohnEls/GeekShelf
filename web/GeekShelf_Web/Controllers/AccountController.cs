using Microsoft.AspNetCore.Mvc;
namespace GeekShelf_Web.Controllers;
public class AccountController : Controller
{
    public IActionResult Login() => View("Auth", false);
    public IActionResult Register() => View("Auth", true);
}
