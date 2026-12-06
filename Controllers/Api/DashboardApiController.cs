using Microsoft.AspNetCore.Mvc;
using NekoDash.Models;
using NekoDash.Services;

namespace NekoDash.Controllers.Api;

/// <summary>Данные для дашборда: сводка, график, разбивка по моделям, последние запросы.</summary>
public class DashboardApiController : ApiBaseController
{
    public DashboardApiController(Store store) : base(store) { }

    /// <summary>GET /api/dashboard/summary — карточки сверху.</summary>
    [HttpGet("api/dashboard/summary")]
    public IActionResult Summary()
    {
        var now = DateTime.Now;
        var today = now.Date;
        var weekAgo = now.AddDays(-7);
        var twoWeeksAgo = now.AddDays(-14);

        var payload = Store.Read(d =>
        {
            var user = CurrentUser(d);
            if (user == null) return null;

            var logs = d.Logs.Where(l => l.UserId == user.Id).ToList();
            var week = logs.Where(l => l.CreatedAt >= weekAgo).ToList();
            var prev = logs.Where(l => l.CreatedAt >= twoWeeksAgo && l.CreatedAt < weekAgo).ToList();
            var todayLogs = logs.Where(l => l.CreatedAt >= today).ToList();

            var tokens = d.Tokens.Where(t => t.UserId == user.Id).ToList();

            double Sum(IEnumerable<UsageLog> src) => src.Sum(l => l.Cost);
            var spentWeek = Sum(week);
            var spentPrev = Sum(prev);
            var ok = week.Count(l => l.Status == 200);

            return new
            {
                balance = Math.Round(user.Balance, 2),
                spentTotal = Math.Round(logs.Sum(l => l.Cost), 2),
                spentToday = Math.Round(Sum(todayLogs), 2),
                requestsToday = todayLogs.Count,
                tokensToday = todayLogs.Sum(l => l.TotalTokens),

                spentWeek = Math.Round(spentWeek, 2),
                requestsWeek = week.Count,
                spentWeekDelta = spentPrev > 0
                    ? Math.Round((spentWeek - spentPrev) / spentPrev * 100, 1)
                    : 0,
                requestsWeekDelta = prev.Count > 0
                    ? Math.Round((week.Count - prev.Count) / (double)prev.Count * 100, 1)
                    : 0,

                successRate = week.Count > 0 ? Math.Round(ok * 100.0 / week.Count, 1) : 100,
                avgLatency = week.Count > 0 ? (int)week.Average(l => l.LatencyMs) : 0,
                avgCost = week.Count > 0 ? Math.Round(spentWeek / week.Count, 3) : 0,

                tokensCount = tokens.Count,
                activeTokens = tokens.Count(t => t.Enabled),
                memberSince = user.CreatedAt.ToString("dd.MM.yyyy")
            };
        });

        return payload == null ? NotFound(new { error = "Пользователь не найден" }) : Ok(payload);
    }

    /// <summary>GET /api/dashboard/series?days=14 — данные для графика.</summary>
    [HttpGet("api/dashboard/series")]
    public IActionResult Series(int days = 14)
    {
        days = Math.Clamp(days, 3, 30);
        var from = DateTime.Now.Date.AddDays(-(days - 1));

        var payload = Store.Read(d =>
        {
            var logs = d.Logs
                .Where(l => l.UserId == UserId && l.CreatedAt >= from)
                .ToList();

            var labels = new List<string>();
            var spent = new List<double>();
            var requests = new List<int>();
            var errors = new List<int>();

            for (var i = 0; i < days; i++)
            {
                var day = from.AddDays(i);
                var dayLogs = logs.Where(l => l.CreatedAt.Date == day).ToList();

                labels.Add(day.ToString("dd.MM"));
                spent.Add(Math.Round(dayLogs.Sum(l => l.Cost), 2));
                requests.Add(dayLogs.Count);
                errors.Add(dayLogs.Count(l => l.Status != 200));
            }

            return new { days, labels, spent, requests, errors };
        });

        return Ok(payload);
    }

    /// <summary>GET /api/dashboard/models?days=14 — расход по моделям.</summary>
    [HttpGet("api/dashboard/models")]
    public IActionResult ByModel(int days = 14)
    {
        days = Math.Clamp(days, 1, 30);
        var from = DateTime.Now.AddDays(-days);

        var payload = Store.Read(d =>
        {
            var models = d.Models.ToDictionary(m => m.Name, m => m.Vendor);
            var logs = d.Logs.Where(l => l.UserId == UserId && l.CreatedAt >= from).ToList();

            var total = logs.Sum(l => l.Cost);

            return logs
                .GroupBy(l => l.Model)
                .Select(g => new
                {
                    model = g.Key,
                    vendor = models.TryGetValue(g.Key, out var v) ? v : "—",
                    requests = g.Count(),
                    tokens = g.Sum(l => l.TotalTokens),
                    cost = Math.Round(g.Sum(l => l.Cost), 2),
                    share = total > 0 ? Math.Round(g.Sum(l => l.Cost) / total * 100, 1) : 0
                })
                .OrderByDescending(x => x.cost)
                .ToList();
        });

        return Ok(payload);
    }

    /// <summary>GET /api/dashboard/recent?take=8 — последние запросы.</summary>
    [HttpGet("api/dashboard/recent")]
    public IActionResult Recent(int take = 8)
    {
        take = Math.Clamp(take, 1, 50);

        var payload = Store.Read(d => d.Logs
            .Where(l => l.UserId == UserId)
            .OrderByDescending(l => l.CreatedAt)
            .Take(take)
            .Select(l => new
            {
                at = l.CreatedAt.ToString("dd.MM HH:mm:ss"),
                model = l.Model,
                token = l.TokenName,
                tokens = l.TotalTokens,
                cost = Math.Round(l.Cost, 4),
                latency = l.LatencyMs,
                status = l.Status
            })
            .ToList());

        return Ok(payload);
    }

    public record SimulateRequest(int Count);

    /// <summary>POST /api/simulate — сгенерировать трафик и обновить квоту.</summary>
    [HttpPost("api/simulate")]
    public IActionResult Simulate([FromBody] SimulateRequest? req)
    {
        var count = Math.Clamp(req?.Count ?? 12, 1, 200);

        var created = Store.Mutate(d =>
        {
            var user = CurrentUser(d);
            if (user == null) return -1;
            return UsageSimulator.Generate(d, user, count).Count;
        });

        if (created < 0) return NotFound(new { error = "Пользователь не найден" });
        return Ok(new { ok = true, created });
    }
}
