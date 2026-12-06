using System.Text.Json;
using NekoDash.Models;

namespace NekoDash.Services;

/// <summary>
/// Хранилище данных в одном JSON-файле (App_Data/store.json).
/// Сознательно без EF Core: проект ставится и запускается одной командой, без NuGet.
/// </summary>
public sealed class Store
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly object _sync = new();
    private readonly string _file;

    public AppData Data { get; private set; }

    public Store(IWebHostEnvironment env)
    {
        _file = Path.Combine(env.ContentRootPath, "App_Data", "store.json");
        Directory.CreateDirectory(Path.GetDirectoryName(_file)!);

        if (File.Exists(_file))
        {
            try
            {
                Data = JsonSerializer.Deserialize<AppData>(File.ReadAllText(_file), Json) ?? Seed.Build();
            }
            catch (JsonException)
            {
                Data = Seed.Build();
            }
        }
        else
        {
            Data = Seed.Build();
        }

        Save();
    }

    /// <summary>Чтение снимка данных под блокировкой.</summary>
    public T Read<T>(Func<AppData, T> query)
    {
        lock (_sync) return query(Data);
    }

    /// <summary>Изменение данных с последующей записью на диск.</summary>
    public T Mutate<T>(Func<AppData, T> action)
    {
        lock (_sync)
        {
            var result = action(Data);
            Save();
            return result;
        }
    }

    public void Mutate(Action<AppData> action) => Mutate<object?>(d => { action(d); return null; });

    private void Save()
    {
        var tmp = _file + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(Data, Json));
        File.Move(tmp, _file, true);
    }
}
