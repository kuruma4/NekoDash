using Microsoft.AspNetCore.Mvc;
using NekoDash.Services;

namespace NekoDash.Controllers.Api;

/// <summary>Журнал запросов: постраничный вывод с фильтрами.</summary>
public class LogsApiController : ApiBaseController
{
    public LogsApiController(Store store) : base(store) { }

    /// <summary>GET /api/logs?page=1&size=15&model=&status=&q=&days=30</summary>
    [HttpGet("api/logs")]
    public IActionResult List(int page = 1, int size = 15, string? model = null, string? status = null,
        string? q = null, int days = 30)
    {
        page = Math.Max(1, page);
        size = Math.Clamp(size, 5, 100);
        var from = DateTime.Now.AddDays(-Math.Clamp(days, 1, 30));

        var payload = Store.Read(d =>
        {
            var all = d.Logs
                .Where(l => l.UserId == UserId && l.CreatedAt >= from)
                .AsEnumerable();

            if (!string.IsNullOrWhiteSpace(model)) all = all.Where(l => l.Model == model);

            if (!string.IsNullOrWhiteSpace(status))
            {
                all = status switch
                {
                    "ok" => all.Where(l => l.Status == 200),
                    "error" => all.Where(l => l.Status != 200),
                    _ => all
                };
            }

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim().ToLowerInvariant();
                all = all.Where(l =>
                    l.Model.ToLowerInvariant().Contains(term) ||
                    l.TokenName.ToLowerInvariant().Contains(term));
            }

            var filtered = all.OrderByDescending(l => l.CreatedAt).ToList();
            var total = filtered.Count;
            var pages = (int)Math.Ceiling(total / (double)size);
            if (pages > 0 && page > pages) page = pages;

            var items = filtered
                .Skip((page - 1) * size)
                .Take(size)
                .Select(l => new
                {
                    id = l.Id,
                    at = l.CreatedAt.ToString("dd.MM HH:mm:ss"),
                    model = l.Model,
                    token = l.TokenName,
                    prompt = l.PromptTokens,
                    completion = l.CompletionTokens,
                    tokens = l.TotalTokens,
                    cost = Math.Round(l.Cost, 4),
                    latency = l.LatencyMs,
                    status = l.Status
                })
                .ToList();

            var modelNames = d.Logs
                .Where(l => l.UserId == UserId)
                .Select(l => l.Model)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            return new
            {
                items,
                total,
                page,
                size,
                pages,
                sumCost = Math.Round(filtered.Sum(l => l.Cost), 2),
                sumTokens = filtered.Sum(l => l.TotalTokens),
                models = modelNames
            };
        });

        return Ok(payload);
    }
}
