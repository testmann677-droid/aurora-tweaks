using System.Text.Json;
using System.Text.Json.Serialization;
using AuroraTweaks.Core.Abstractions;
using AuroraTweaks.Core.Models;

namespace AuroraTweaks.Core.Engine;

/// <summary>Revert records stored as %localappdata%\AuroraTweaks\Revert\{id}.json.</summary>
public sealed class JsonRevertStore : IRevertStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _directory;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public JsonRevertStore(string revertDirectory)
    {
        _directory = revertDirectory;
        Directory.CreateDirectory(_directory);
    }

    private string PathFor(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || id.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || id.Contains("..") || id.Contains('/') || id.Contains('\\'))
            throw new ArgumentException("Revert id must be a file-safe identifier.", nameof(id));
        return Path.Combine(_directory, id + ".json");
    }

    public async Task SaveAsync(RevertRecord record, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(record);
        var path = PathFor(record.Id);
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            Directory.CreateDirectory(_directory);
            var temp = path + ".tmp";
            await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(record, JsonOptions), ct).ConfigureAwait(false);
            File.Move(temp, path, overwrite: true);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<RevertRecord?> GetAsync(string id, CancellationToken ct = default)
    {
        var path = PathFor(id);
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            return await ReadFileAsync(path, ct).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<RevertRecord>> GetAllAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (!Directory.Exists(_directory)) return [];
            var list = new List<RevertRecord>();
            foreach (var file in Directory.EnumerateFiles(_directory, "*.json"))
            {
                var record = await ReadFileAsync(file, ct).ConfigureAwait(false);
                if (record is not null) list.Add(record);
            }
            return list.OrderBy(r => r.AppliedAtUtc).ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task DeleteAsync(string id, CancellationToken ct = default)
    {
        var path = PathFor(id);
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            await Task.Run(() =>
            {
                if (File.Exists(path)) File.Delete(path);
            }, ct).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> ExistsAsync(string id, CancellationToken ct = default) =>
        await GetAsync(id, ct).ConfigureAwait(false) is not null;

    private static async Task<RevertRecord?> ReadFileAsync(string path, CancellationToken ct)
    {
        if (!File.Exists(path)) return null;
        try
        {
            var json = await File.ReadAllTextAsync(path, ct).ConfigureAwait(false);
            return JsonSerializer.Deserialize<RevertRecord>(json, JsonOptions);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}

/// <summary>Append-only JSON-lines activity log for the Dashboard "Recent changes" list.</summary>
public sealed class ChangeLogService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _file;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public ChangeLogService(string filePath)
    {
        _file = filePath;
        Directory.CreateDirectory(Path.GetDirectoryName(filePath) ?? ".");
    }

    public async Task AddAsync(ChangeLogEntry entry, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file) ?? ".");
            var line = JsonSerializer.Serialize(entry, JsonOptions) + Environment.NewLine;
            await File.AppendAllTextAsync(_file, line, ct).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<ChangeLogEntry>> GetRecentAsync(int count = 20, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (!File.Exists(_file)) return [];
            var lines = await File.ReadAllLinesAsync(_file, ct).ConfigureAwait(false);
            var entries = new List<ChangeLogEntry>();
            foreach (var line in lines.Reverse().Take(Math.Max(1, count)))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                try
                {
                    var entry = JsonSerializer.Deserialize<ChangeLogEntry>(line, JsonOptions);
                    if (entry is not null) entries.Add(entry);
                }
                catch (JsonException)
                {
                    // Skip a damaged line and keep the rest of the log.
                }
            }
            return entries;
        }
        finally
        {
            _gate.Release();
        }
    }
}
