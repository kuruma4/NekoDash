using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NekoDash.Services;

namespace NekoDash.Controllers.Api;

/// <summary>Каталог моделей и цен.</summary>
[ApiController]
[Authorize]
public class ModelsApiController : ApiBaseController
{
    public ModelsApiController(Store store) : base(store) { }

    /// <summary>GET /api/models?q=gpt&amp;type=chat</summary>
    [HttpGet("api/models")]
    public IActionResult List(string? q = null, string? type = null)
    {
        var items = Store.Read(d => d.Models
            .Where(m => string.IsNullOrWhiteSpace(type) || m.Type == type)
            .Where(m => string.IsNullOrWhiteSpace(q)
                        || m.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                        || m.Vendor.Contains(q, StringComparison.OrdinalIgnoreCase))
            .OrderBy(m => m.Type)
            .ThenBy(m => m.Input)
            .Select(m => new
            {
                name = m.Name,
                vendor = m.Vendor,
                input = m.Input,
                output = m.Output,
                type = m.Type,
                context = m.Context
            })
            .ToList());

        return Ok(items);
    }
}
