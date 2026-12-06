using NekoDash.Models;

namespace NekoDash.Services;

/// <summary>
/// Демо-данные: пользователь demo@neko.ru / demo1234, каталог моделей и
/// 30 дней истории запросов — чтобы графики на дашборде были не пустые.
/// </summary>
public static class Seed
{
    public static readonly ModelPrice[] Catalog =
    {
        new() { Name = "gpt-4o", Vendor = "OpenAI", Input = 180, Output = 720, Context = 128_000 },
        new() { Name = "gpt-4o-mini", Vendor = "OpenAI", Input = 11, Output = 44, Context = 128_000 },
        new() { Name = "gpt-4.1", Vendor = "OpenAI", Input = 145, Output = 580, Context = 1_000_000 },
        new() { Name = "o4-mini", Vendor = "OpenAI", Input = 80, Output = 320, Context = 200_000 },
        new() { Name = "claude-3-5-sonnet", Vendor = "Anthropic", Input = 220, Output = 1100, Context = 200_000 },
        new() { Name = "claude-3-haiku", Vendor = "Anthropic", Input = 18, Output = 90, Context = 200_000 },
        new() { Name = "claude-opus-4", Vendor = "Anthropic", Input = 1100, Output = 5500, Context = 200_000 },
        new() { Name = "gemini-2.0-flash", Vendor = "Google", Input = 7, Output = 28, Context = 1_000_000 },
        new() { Name = "deepseek-chat", Vendor = "DeepSeek", Input = 19, Output = 76, Context = 64_000 },
        new() { Name = "deepseek-reasoner", Vendor = "DeepSeek", Input = 40, Output = 160, Context = 64_000 },
        new() { Name = "qwen-max", Vendor = "Alibaba", Input = 110, Output = 440, Context = 32_000 },
        new() { Name = "grok-3-mini", Vendor = "xAI", Input = 22, Output = 88, Context = 131_000 },
        new() { Name = "text-embedding-3-small", Vendor = "OpenAI", Input = 2, Output = 0, Type = "embed", Context = 8_191 },
        new() { Name = "llama-3.3-70b", Vendor = "Meta", Input = 35, Output = 140, Context = 128_000 }
    };

    public static AppData Build()
    {
        var rnd = new Random(20261030); // фиксированный seed -> стабильные демо-данные
        var now = DateTime.Now;

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "demo@neko.ru",
            DisplayName = "Фёдор",
            PasswordHash = PasswordHasher.Hash("demo1234"),
            CreatedAt = now.AddDays(-64)
        };

        var data = new AppData
        {
            Users = { user },
            Models = Catalog.Select(m => new ModelPrice
            {
                Name = m.Name, Vendor = m.Vendor, Input = m.Input,
                Output = m.Output, Type = m.Type, Context = m.Context
            }).ToList()
        };

        var tokens = new List<ApiToken>
        {
            new()
            {
                Id = Guid.NewGuid(), UserId = user.Id, Name = "production", Key = PasswordHasher.NewApiKey(),
                Unlimited = true, CreatedAt = now.AddDays(-40), Enabled = true
            },
            new()
            {
                Id = Guid.NewGuid(), UserId = user.Id, Name = "cursor-ide", Key = PasswordHasher.NewApiKey(),
                Unlimited = false, QuotaLimit = 400, CreatedAt = now.AddDays(-21), Enabled = true
            },
            new()
            {
                Id = Guid.NewGuid(), UserId = user.Id, Name = "old-test", Key = PasswordHasher.NewApiKey(),
                Unlimited = false, QuotaLimit = 50, Used = 50, CreatedAt = now.AddDays(-55), Enabled = false
            }
        };
        data.Tokens.AddRange(tokens);

        // 30 дней истории: 6-40 запросов в сутки, веса по моделям, ~2% ошибок.
        var chatModels = data.Models.Where(m => m.Type == "chat").ToList();
        double spent = 0;

        for (var d = 29; d >= 0; d--)
        {
            var day = now.Date.AddDays(-d);
            var weekendDrop = day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? 0.55 : 1.0;
            var count = (int)Math.Round(rnd.Next(6, 41) * weekendDrop);

            // сегодня — только часть дня прошла
            if (d == 0) count = Math.Max(3, count / 2);

            for (var i = 0; i < count; i++)
            {
                var model = PickModel(chatModels, rnd);
                var prompt = rnd.Next(180, 5200);
                var completion = rnd.Next(40, 1600);
                var cost = prompt * model.Input / 1_000_000d + completion * model.Output / 1_000_000d;

                var roll = rnd.NextDouble();
                var status = roll < 0.02 ? 429 : roll < 0.995 ? 200 : 500;
                if (status != 200) cost = 0;

                var token = tokens[rnd.Next(0, d > 21 ? 3 : 2)];
                if (!token.Enabled && rnd.NextDouble() > 0.15) token = tokens[0];

                var at = day
                    .AddHours(rnd.Next(8, 24))
                    .AddMinutes(rnd.Next(0, 60))
                    .AddSeconds(rnd.Next(0, 60));
                if (at > now) at = now.AddMinutes(-rnd.Next(1, 120));

                data.Logs.Add(new UsageLog
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    TokenId = token.Id,
                    TokenName = token.Name,
                    Model = model.Name,
                    PromptTokens = prompt,
                    CompletionTokens = completion,
                    Cost = Math.Round(cost, 4),
                    LatencyMs = rnd.Next(320, 4200),
                    Status = status,
                    CreatedAt = at
                });

                spent += cost;
                token.Used += cost;
            }
        }

        user.Balance = Math.Round(2500 - spent, 2);
        data.Logs = data.Logs.OrderBy(l => l.CreatedAt).ToList();

        // проставляем "последнее использование" по самому свежему логу ключа
        foreach (var token in tokens)
        {
            var last = data.Logs.LastOrDefault(l => l.TokenId == token.Id);
            token.LastUsedAt = last?.CreatedAt;
            token.Used = Math.Round(data.Logs.Where(l => l.TokenId == token.Id).Sum(l => l.Cost), 2);
        }

        return data;
    }

    private static ModelPrice PickModel(List<ModelPrice> chat, Random rnd)
    {
        // нелинейный вес: дешёвые модели вызывают чаще
        var weights = chat.Select(m => 1.0 / Math.Sqrt(m.Input + 5)).ToArray();
        var total = weights.Sum();
        var r = rnd.NextDouble() * total;
        for (var i = 0; i < chat.Count; i++)
        {
            r -= weights[i];
            if (r <= 0) return chat[i];
        }

        return chat[^1];
    }
}
