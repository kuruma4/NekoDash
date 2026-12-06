using Microsoft.AspNetCore.Mvc;
using NekoDash.Services;

namespace NekoDash.Controllers;

public class AccountController : Controller
{
    private readonly Store _store;

    public AccountController(Store store) => _store = store;

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View();
    }

    /// <summary>Страница профиля (минимум: данные пользователя + сводка).</summary>
    [HttpGet]
    public IActionResult Profile()
    {
        return RedirectToAction("Index", "Home");
    }
}
