using SocialMediaPresence.Configuration;

namespace SocialMediaPresence.Services;

public class XServiceFactory
{
    private readonly List<XApiConfig> _accounts;
    private readonly Dictionary<string, XService> _instances = new(StringComparer.OrdinalIgnoreCase);

    public XServiceFactory(List<XApiConfig> accounts)
    {
        _accounts = accounts ?? new List<XApiConfig>();
    }

    public XService GetService()
    {
        var accountName = "other";
        if (string.IsNullOrWhiteSpace(accountName))
        {
            throw new ArgumentException("Account name cannot be empty", nameof(accountName));
        }

        // Return cached instance if exists
        if (_instances.TryGetValue(accountName, out var existingService))
        {
            return existingService;
        }

        // Find account config
        var config = _accounts.FirstOrDefault(a => 
            string.Equals(a.Name, accountName, StringComparison.OrdinalIgnoreCase));

        if (config == null)
        {
            throw new InvalidOperationException($"X account '{accountName}' not found in configuration");
        }

        // Create and cache new instance
        var service = new XService(config);
        _instances[accountName] = service;

        return service;
    }

    public IEnumerable<string> GetAvailableAccounts()
    {
        return _accounts.Select(a => a.Name);
    }

    public bool HasAccount(string accountName)
    {
        return _accounts.Any(a => 
            string.Equals(a.Name, accountName, StringComparison.OrdinalIgnoreCase));
    }
}

