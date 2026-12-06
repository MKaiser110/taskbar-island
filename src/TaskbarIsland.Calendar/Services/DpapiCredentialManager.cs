using System.Security.Cryptography;

using Microsoft.Extensions.Logging;

using TaskbarIsland.Config.ConfigModels;

namespace TaskbarIsland.Calendar.Services;

public interface ICredentialManagerService
{
    string? GetPassword(string accountId);
    bool SetPassword(string accountId, string username, string password);
    bool RemovePassword(string accountId);
}

public sealed class DpapiCredentialManager : ICredentialManagerService
{
    private readonly ILogger<DpapiCredentialManager> _logger;
    private const string EntropyString = "TaskbarIsland_CalDav_Credentials";
    private static readonly byte[] Entropy = System.Text.Encoding.UTF8.GetBytes(EntropyString);

    public DpapiCredentialManager(ILogger<DpapiCredentialManager> logger)
    {
        _logger = logger;
    }

    public string? GetPassword(string accountId)
    {
        try
        {
            var keyName = GetKeyName(accountId);
            var storedValue = GetStoredValue(keyName);
            if (storedValue == null)
            {
                return null;
            }
            var protectedData = ProtectedData.Unprotect(
                Convert.FromBase64String(storedValue),
                Entropy,
                DataProtectionScope.CurrentUser);

            return System.Text.Encoding.UTF8.GetString(protectedData);
        }
        catch (CryptographicException)
        {
            _logger.LogDebug("No credential found for account {AccountId}", accountId);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve password for account {AccountId}", accountId);
            return null;
        }
    }

    public bool SetPassword(string accountId, string username, string password)
    {
        try
        {
            var keyName = GetKeyName(accountId);
            var data = System.Text.Encoding.UTF8.GetBytes(password);
            var protectedData = ProtectedData.Protect(data, Entropy, DataProtectionScope.CurrentUser);
            var base64 = Convert.ToBase64String(protectedData);

            SetStoredValue(keyName, base64);

            _logger.LogInformation("Password saved for account {AccountId}", accountId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save password for account {AccountId}", accountId);
            return false;
        }
    }

    public bool RemovePassword(string accountId)
    {
        try
        {
            var keyName = GetKeyName(accountId);
            RemoveStoredValue(keyName);

            _logger.LogInformation("Password removed for account {AccountId}", accountId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to remove password for account {AccountId}", accountId);
            return false;
        }
    }

    private static string GetKeyName(string accountId) => $"TaskbarIsland_CalDav_{accountId}";

    private static string? GetStoredValue(string keyName)
    {
        using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\TaskbarIsland\Credentials");
        return key?.GetValue(keyName) as string;
    }

    private static void SetStoredValue(string keyName, string value)
    {
        using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\TaskbarIsland\Credentials", true);
        key?.SetValue(keyName, value);
    }

    private static void RemoveStoredValue(string keyName)
    {
        using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\TaskbarIsland\Credentials", true);
        key?.DeleteValue(keyName, false);
    }
}