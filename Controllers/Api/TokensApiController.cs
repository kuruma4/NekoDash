using Microsoft.AspNetCore.Mvc;
using NekoDash.Services;

namespace NekoDash.Controllers.Api;

/// <summary>CRUD по API-ключам: список, создание, включение/выключение, удаление.</summary>
public class TokensApiController : ApiBaseController
{
    public TokensApiController(Store store) : base(store) { }

    private object Shape(Models.ApiToken t) => new
    {
        id = t.Id,
        name = t.Name,
        key = t.Key,
        unlimited = t.Unlimited,
        quotaLimit = t.QuotaLimit,
        used = Math.Round(t.Used, 2),
        remaining = t.Unlimited ? (double?)null : Math.Round(Math.Max(0, t.QuotaLimit - t.Used), 2),
        enabled = t.Enabled,
        createdAt = t.CreatedAt.ToString("dd.MM.yyyy"),
        lastUsedAt = t.LastUsedAt?.ToString("dd.MM HH:mm")
    };

    [HttpGet("api/tokens")]
    public IActionResult List()
    {
        var items = Store.Read(d => d.Tokens
            .Where(t => t.UserId == UserId)
            .OrderByDescending(t => t.CreatedAt)
            .Select(Shape)
            .ToList());

        return Ok(items);
    }

    public record CreateRequest(string? Name, bool Unlimited, double QuotaLimit);

    [HttpPost("api/tokens")]
    public IActionResult Create([FromBody] CreateRequest req)
    {
        var name = (req.Name ?? "").Trim();
        if (name.Length < 2)
            return BadRequest(new { error = "Название ключа — минимум 2 символа" });
        if (name.Length > 40)
            return BadRequest(new { error = "Название слишком длинное (макс. 40)" });
        if (!req.Unlimited && req.QuotaLimit <= 0)
            return BadRequest(new { error = "Укажите лимит в рублях больше нуля" });

        var token = Store.Mutate(d =>
        {
            var t = new Models.ApiToken
            {
                Id = Guid.NewGuid(),
                UserId = UserId,
                Name = name,
                Key = PasswordHasher.NewApiKey(),
                Unlimited = req.Unlimited,
                QuotaLimit = req.Unlimited ? 0 : Math.Round(req.QuotaLimit, 2),
                Enabled = true,
                CreatedAt = DateTime.Now
            };

            d.Tokens.Add(t);
            return t;
        });

        return Ok(Shape(token));
    }

    [HttpPost("api/tokens/{id:guid}/toggle")]
    public IActionResult Toggle(Guid id)
    {
        var result = Store.Mutate<object?>(d =>
        {
            var t = d.Tokens.FirstOrDefault(x => x.Id == id && x.UserId == UserId);
            if (t == null) return null;

            t.Enabled = !t.Enabled;
            return new { id = t.Id, enabled = t.Enabled };
        });

        return result == null ? NotFound(new { error = "Ключ не найден" }) : Ok(result);
    }

    [HttpDelete("api/tokens/{id:guid}")]
    public IActionResult Delete(Guid id)
    {
        var removed = Store.Mutate(d =>
        {
            var t = d.Tokens.FirstOrDefault(x => x.Id == id && x.UserId == UserId);
            if (t == null) return false;

            d.Tokens.Remove(t);
            return true;
        });

        return removed ? Ok(new { ok = true }) : NotFound(new { error = "Ключ не найден" });
    }
}
