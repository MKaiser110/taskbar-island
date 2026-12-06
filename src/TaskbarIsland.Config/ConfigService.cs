using System.ComponentModel;
using System.IO;
using System.Text.Json;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using TaskbarIsland.Config.ConfigModels;
using TaskbarIsland.Core.Interfaces;
using TaskbarIsland.Core.Models;

namespace TaskbarIsland.Config;

public sealed class ConfigService : IConfigService, IDisposable
{
    private readonly ILogger<ConfigService> _logger;
    private readonly string _configPath;
    private readonly string _schemaPath;
    private readonly JsonSerializerOptions _jsonOptions;
    private FileSystemWatcher? _watcher;
    private AppConfig _currentConfig;
    private bool _disposed;

    public AppConfig Current => _currentConfig;

    public event Action<AppConfig>? ConfigChanged;
    public event PropertyChangedEventHandler? PropertyChanged;

    public ConfigService(ILogger<ConfigService> logger)
    {
        _logger = logger;
        _configPath = GetConfigPath();
        _schemaPath = Path.Combine(Path.GetDirectoryName(_configPath)!, "config.schema.json");
        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        _currentConfig = LoadConfig();
        SetupFileWatcher();
        GenerateSchema();
    }

    private string GetConfigPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var dir = Path.Combine(appData, "TaskbarIsland");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "config.json");
    }

    private AppConfig LoadConfig()
    {
        try
        {
            if (File.Exists(_configPath))
            {
                var json = File.ReadAllText(_configPath);
                var config = JsonSerializer.Deserialize<AppConfig>(json, _jsonOptions);
                if (config != null)
                {
                    _logger.LogInformation("Configuration loaded from {Path}", _configPath);
                    return config;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load config from {Path}, using defaults", _configPath);
        }

        _logger.LogInformation("Using default configuration");
        return new AppConfig();
    }

    private void SetupFileWatcher()
    {
        try
        {
            var directory = Path.GetDirectoryName(_configPath)!;
            _watcher = new FileSystemWatcher(directory, Path.GetFileName(_configPath))
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size,
                EnableRaisingEvents = true
            };
            _watcher.Changed += OnConfigFileChanged;
            _logger.LogDebug("File watcher started for {Path}", _configPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to start file watcher for config");
        }
    }

    private void OnConfigFileChanged(object sender, FileSystemEventArgs e)
    {
        try
        {
            Task.Delay(100).ContinueWith(_ =>
            {
                try
                {
                    var newConfig = LoadConfig();
                    _currentConfig = newConfig;
                    ConfigChanged?.Invoke(newConfig);
                    OnPropertyChanged(nameof(Current));
                    _logger.LogInformation("Configuration reloaded from file");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to reload configuration");
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling config file change");
        }
    }

    public async Task SaveAsync()
    {
        try
        {
            var json = JsonSerializer.Serialize(_currentConfig, _jsonOptions);
            await File.WriteAllTextAsync(_configPath, json);
            _logger.LogInformation("Configuration saved to {Path}", _configPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save configuration to {Path}", _configPath);
            throw;
        }
    }

    public void UpdateConfig(Action<AppConfig> updateAction)
    {
        var newConfig = _currentConfig with { };
        updateAction(newConfig);
        _currentConfig = newConfig;

        ConfigChanged?.Invoke(_currentConfig);
        OnPropertyChanged(nameof(Current));
    }

    private void GenerateSchema()
    {
        try
        {
            var schema = JsonSchemaGenerator.Generate(typeof(AppConfig));
            var schemaJson = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_schemaPath, schemaJson);
            _logger.LogDebug("JSON schema generated at {Path}", _schemaPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to generate JSON schema");
        }
    }

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _watcher?.Dispose();
            _disposed = true;
        }
    }
}

public interface IConfigService : INotifyPropertyChanged
{
    AppConfig Current { get; }
    Task SaveAsync();
    event Action<AppConfig>? ConfigChanged;
    void UpdateConfig(Action<AppConfig> updateAction);
}