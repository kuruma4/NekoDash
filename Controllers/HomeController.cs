using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NekoDash.Services;

namespace NekoDash.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly Store _store;

    public HomeController(Store store) => _store = store;

    public IActionResult Index()
    {
        var email = User.Identity?.Name ?? "";
        var user = _store.Read(d => d.Users.FirstOrDefault(u => u.Email == email));
        ViewBag.DisplayName = user?.DisplayName ?? "гость";
        ViewBag.Email = email;
        ViewBag.Balance = user?.Balance ?? 0;
        return View();
    }

    [AllowAnonymous]
    public IActionResult Error() => View();
}
