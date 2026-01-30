using PlaywrightFramework.Core.Configuration;

namespace PlaywrightFramework.Core.Interfaces
{
    /// <summary>
    /// Interface for configuration management
    /// Follows Dependency Inversion Principle - depend on abstraction, not concrete implementation
    /// </summary>
    public interface IConfigurationManager
    {
        string GetValue(string key);
        T GetSection<T>(string sectionName) where T : new();
        string GetEnvironmentUrl();
        string GetEnvironmentApiUrl();
        TestSettings GetTestSettings();
        ZephyrConfig GetZephyrConfig();
        SauceLabsConfig GetSauceLabsConfig();
    }
}
