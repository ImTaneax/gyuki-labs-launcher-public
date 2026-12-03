using System.IO;
using System.Text;
using System.Text.Json;

namespace GyukiLabs.Launcher.Core.Configuration;

/// <summary>
/// JSON-basierte Konfigurationsverwaltung mit Schema-Versionierung.
/// Bietet threadsichere Lese-/Schreiboperationen für die Konfigurationspersistenz.
/// </summary>
public sealed class JsonConfigurationStore : IConfigurationStore
{
    private readonly string _path;
    private readonly object _lockObject = new object();
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
    };

    public JsonConfigurationStore(string path) => _path = path;

    public Task<LauncherConfiguration?> LoadAsync(CancellationToken cancellationToken = default)
    {
        lock (_lockObject)
        {
            try
            {
                return Task.FromResult(LoadInternal());
            }
            catch
            {
                return Task.FromResult<LauncherConfiguration?>(null);
            }
        }
    }

    public Task SaveAsync(LauncherConfiguration configuration, CancellationToken cancellationToken = default)
    {
        lock (_lockObject)
        {
            SaveInternal(configuration);
        }

        return Task.CompletedTask;
    }

    public Task<LauncherConfiguration> UpdateAsync(Action<LauncherConfiguration> update, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);

        lock (_lockObject)
        {
            var configuration = LoadInternal() ?? new LauncherConfiguration();
            update(configuration);
            if (string.IsNullOrWhiteSpace(configuration.SchemaVersion))
            {
                configuration.SchemaVersion = "1";
            }
            SaveInternal(configuration);
            return Task.FromResult(configuration);
        }
    }

    private LauncherConfiguration? LoadInternal()
    {
        if (!File.Exists(_path))
        {
            return null;
        }

        var json = File.ReadAllText(_path);
        var configuration = JsonSerializer.Deserialize<LauncherConfiguration>(json);
        if (configuration is null || configuration.SchemaVersion != "1")
        {
            return null;
        }

        return configuration;
    }

    private void SaveInternal(LauncherConfiguration configuration)
    {
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(configuration, SerializerOptions);
        var tempPath = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";

        try
        {
            File.WriteAllText(tempPath, json, Encoding.UTF8);

            if (File.Exists(_path))
            {
                File.Replace(tempPath, _path, null);
            }
            else
            {
                File.Move(tempPath, _path);
            }
        }
        finally
        {
            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch
            {
                // Best effort cleanup.
            }
        }
    }
}
