using NekoDash.Models;

namespace NekoDash.Services;

/// <summary>
/// Генератор "живого" трафика: имитирует запросы к моделям, пишет логи и
/// списывает квоту. Нужен только для демонстрации — в реальном шлюзе на этом
/// месте была бы проксировка к провайдеру LLM.
/// </summary>
public static class UsageSimulator
{
    private static readonly int[] PromptRange = { 220, 1800, 5200 };
    private static readonly int[] CompletionRange = { 60, 380, 1400 };

    public static List<UsageLog> Generate(AppData data, User user, int count)
    {
        var rnd = Random.Shared;
        var models = data.Models.Where(m => m.Type == "chat").ToList();
        if (models.Count == 0) return new List<UsageLog>();

        var tokens = data.Tokens.Where(t => t.UserId == user.Id && t.Enabled).ToList();
        var created = new List<UsageLog>();

        for (var i = 0; i < count; i++)
        {
            var model = models[rnd.Next(models.Count)];
            var prompt = rnd.Next(PromptRange[0], PromptRange[^1]);
            var completion = rnd.Next(CompletionRange[0], CompletionRange[^1]);
            var cost = Math.Round(prompt * model.Input / 1_000_000d + completion * model.Output / 1_000_000d, 4);

            // 6% запросов падают -> видно на графике success rate
            var roll = rnd.NextDouble();
            var status = roll < 0.04 ? 429 : roll < 0.06 ? 500 : 200;
            if (status != 200) cost = 0;

            var token = tokens.Count > 0 ? tokens[rnd.Next(tokens.Count)] : null;

            var log = new UsageLog
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                TokenId = token?.Id,
                TokenName = token?.Name ?? "—",
                Model = model.Name,
                PromptTokens = prompt,
                CompletionTokens = completion,
                Cost = cost,
                LatencyMs = rnd.Next(280, 4300),
                Status = status,
                CreatedAt = DateTime.Now
            };

            created.Add(log);
            data.Logs.Add(log);

            if (token != null)
            {
                token.Used = Math.Round(token.Used + cost, 4);
                token.LastUsedAt = log.CreatedAt;
            }

            user.Balance = Math.Round(Math.Max(0, user.Balance - cost), 2);
        }

        // держим журнал в разумных размерах
        if (data.Logs.Count > 20_000)
            data.Logs = data.Logs.OrderByDescending(l => l.CreatedAt).Take(20_000).ToList();

        return created;
    }
}
