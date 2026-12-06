namespace NekoDash.Models;

/// <summary>Пользователь панели.</summary>
public class User
{
    public Guid Id { get; set; }
    public string Email { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string PasswordHash { get; set; } = "";

    /// <summary>Остаток квоты в рублях.</summary>
    public double Balance { get; set; }

    public DateTime CreatedAt { get; set; }
}

/// <summary>API-ключ (в терминологии new-api — "токен").</summary>
public class ApiToken
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = "";
    public string Key { get; set; } = "";
    public bool Unlimited { get; set; }
    public double QuotaLimit { get; set; }
    public double Used { get; set; }
    public bool Enabled { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
}

/// <summary>Одна строка журнала запросов.</summary>
public class UsageLog
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid? TokenId { get; set; }
    public string TokenName { get; set; } = "";
    public string Model { get; set; } = "";
    public int PromptTokens { get; set; }
    public int CompletionTokens { get; set; }
    public double Cost { get; set; }
    public int LatencyMs { get; set; }
    public int Status { get; set; } = 200;
    public DateTime CreatedAt { get; set; }

    public int TotalTokens => PromptTokens + CompletionTokens;
}

/// <summary>Модель в каталоге с ценой за 1M токенов.</summary>
public class ModelPrice
{
    public string Name { get; set; } = "";
    public string Vendor { get; set; } = "";
    public double Input { get; set; }
    public double Output { get; set; }
    public string Type { get; set; } = "chat";
    public int Context { get; set; }
}

/// <summary>Корневой объект, который лежит в App_Data/store.json.</summary>
public class AppData
{
    public List<User> Users { get; set; } = new();
    public List<ApiToken> Tokens { get; set; } = new();
    public List<UsageLog> Logs { get; set; } = new();
    public List<ModelPrice> Models { get; set; } = new();
}
