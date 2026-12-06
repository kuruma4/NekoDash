using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using NekoDash.Models;
using NekoDash.Services;

namespace NekoDash.Controllers.Api;

[ApiController]
[Route("api/auth")]
public class AuthApiController : ControllerBase
{
    private readonly Store _store;

    public AuthApiController(Store store) => _store = store;

    public record LoginRequest(string Email, string Password);

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Password))
            return BadRequest(new { error = "Заполните e-mail и пароль" });

        var user = _store.Read(d => d.Users.FirstOrDefault(u =>
            string.Equals(u.Email, req.Email.Trim(), StringComparison.OrdinalIgnoreCase)));

        if (user == null || !PasswordHasher.Verify(req.Password, user.PasswordHash))
            return Unauthorized(new { error = "Неверный e-mail или пароль" });

        await SignIn(user);
        return Ok(new { ok = true, redirect = "/", name = user.DisplayName });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] LoginRequest req)
    {
        var email = (req.Email ?? "").Trim().ToLowerInvariant();

        if (!email.Contains('@') || email.Length < 5)
            return BadRequest(new { error = "Некорректный e-mail" });
        var password = req.Password ?? "";
        if (password.Length < 6)
            return BadRequest(new { error = "Пароль должен быть не короче 6 символов" });

        User? created = null;
        var duplicate = false;

        _store.Mutate<object?>(d =>
        {
            if (d.Users.Any(u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase)))
            {
                duplicate = true;
                return null;
            }

            created = new User
            {
                Id = Guid.NewGuid(),
                Email = email,
                DisplayName = email.Split('@')[0],
                PasswordHash = PasswordHasher.Hash(password),
                Balance = 100, // приветственный бонус
                CreatedAt = DateTime.Now
            };

            d.Users.Add(created);
            d.Tokens.Add(new ApiToken
            {
                Id = Guid.NewGuid(),
                UserId = created.Id,
                Name = "default",
                Key = PasswordHasher.NewApiKey(),
                Unlimited = true,
                Enabled = true,
                CreatedAt = DateTime.Now
            });

            return null;
        });

        if (duplicate || created == null)
            return Conflict(new { error = "Пользователь с таким e-mail уже существует" });

        await SignIn(created);
        return Ok(new { ok = true, redirect = "/" });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new { ok = true, redirect = "/Account/Login" });
    }

    private async Task SignIn(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Email),
            new(ClaimTypes.GivenName, user.DisplayName)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true });
    }
}
