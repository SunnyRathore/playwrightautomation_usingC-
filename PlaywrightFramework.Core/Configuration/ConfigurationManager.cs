using Microsoft.Extensions.Configuration;
using System.Text.RegularExpressions;
using PlaywrightFramework.Core.Interfaces;

namespace PlaywrightFramework.Core.Configuration
{
    public class ConfigurationManager : IConfigurationManager
    {
        private static ConfigurationManager? _instance;
        private static readonly object _lock = new();
        private readonly IConfiguration _configuration;
        private readonly Dictionary<string, string> _resolvedSettings;

        private ConfigurationManager()
        {
            var builder = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);

            // Add user secrets for local development
            builder.AddUserSecrets<ConfigurationManager>(optional: true);

            // Add environment variables
            builder.AddEnvironmentVariables();

            _configuration = builder.Build();
            _resolvedSettings = new Dictionary<string, string>();
            
            ResolveTokens();
        }

        public static ConfigurationManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        _instance ??= new ConfigurationManager();
                    }
                }
                return _instance;
            }
        }

        private void ResolveTokens()
        {
            // Get environment name from secrets/environment variables
            var environmentName = _configuration["EnvironmentName"] ?? "DEV";
            
            // Store resolved environment name
            _resolvedSettings["EnvironmentName"] = environmentName;

            // Resolve all tokens in appsettings.json
            ResolveToken("ZephyrBaseUrl", _configuration["ZephyrBaseUrl"]);
            ResolveToken("ZephyrAccessKey", _configuration["ZephyrAccessKey"]);
            ResolveToken("ZephyrSecretKey", _configuration["ZephyrSecretKey"]);
            ResolveToken("ZephyrProjectKey", _configuration["ZephyrProjectKey"]);
            ResolveToken("SauceLabsUsername", _configuration["SauceLabsUsername"]);
            ResolveToken("SauceLabsAccessKey", _configuration["SauceLabsAccessKey"]);
            ResolveToken("SauceLabsTunnelId", _configuration["SauceLabsTunnelId"]);
        }

        private void ResolveToken(string key, string? value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                _resolvedSettings[key] = value;
            }
        }

        public string GetValue(string key)
        {
            // First check resolved settings
            if (_resolvedSettings.ContainsKey(key))
            {
                return _resolvedSettings[key];
            }

            // Then check configuration
            var value = _configuration[key];
            
            // If value contains tokens, try to resolve them
            if (!string.IsNullOrEmpty(value) && value.Contains("#{"))
            {
                value = ResolveTokensInValue(value);
            }

            return value ?? string.Empty;
        }

        private string ResolveTokensInValue(string value)
        {
            var tokenPattern = @"#\{(\w+)\}#";
            var matches = Regex.Matches(value, tokenPattern);

            foreach (Match match in matches)
            {
                var tokenName = match.Groups[1].Value;
                var tokenValue = _resolvedSettings.ContainsKey(tokenName) 
                    ? _resolvedSettings[tokenName] 
                    : _configuration[tokenName] ?? string.Empty;
                
                value = value.Replace(match.Value, tokenValue);
            }

            return value;
        }

        public T GetSection<T>(string sectionName) where T : new()
        {
            var section = new T();
            _configuration.GetSection(sectionName).Bind(section);
            return section;
        }

        public string GetEnvironmentUrl()
        {
            var environmentName = GetValue("EnvironmentName");
            return _configuration[$"Environments:{environmentName}:BaseUrl"] ?? string.Empty;
        }

        public string GetEnvironmentApiUrl()
        {
            var environmentName = GetValue("EnvironmentName");
            return _configuration[$"Environments:{environmentName}:ApiUrl"] ?? string.Empty;
        }

        public TestSettings GetTestSettings()
        {
            var settings = GetSection<TestSettings>("TestSettings");
            settings.Environment = GetValue("EnvironmentName");
            return settings;
        }

        public ZephyrConfig GetZephyrConfig()
        {
            var config = GetSection<ZephyrConfig>("ZephyrConfig");
            config.BaseUrl = GetValue("ZephyrBaseUrl");
            config.AccessKey = GetValue("ZephyrAccessKey");
            config.SecretKey = GetValue("ZephyrSecretKey");
            config.ProjectKey = GetValue("ZephyrProjectKey");
            return config;
        }

        public SauceLabsConfig GetSauceLabsConfig()
        {
            var config = GetSection<SauceLabsConfig>("SauceLabs");
            config.Username = GetValue("SauceLabsUsername");
            config.AccessKey = GetValue("SauceLabsAccessKey");
            config.TunnelIdentifier = GetValue("SauceLabsTunnelId");
            return config;
        }
    }

    public class TestSettings
    {
        public string Environment { get; set; } = "DEV";
        public string Browser { get; set; } = "chromium";
        public bool Headless { get; set; }
        public int SlowMo { get; set; }
        public int Timeout { get; set; } = 30000;
        public bool VideoEnabled { get; set; }
        public bool ScreenshotOnFailure { get; set; }
        public int ParallelWorkers { get; set; } = 1;
    }

    public class ZephyrConfig
    {
        public string BaseUrl { get; set; } = string.Empty;
        public string AccessKey { get; set; } = string.Empty;
        public string SecretKey { get; set; } = string.Empty;
        public string ProjectKey { get; set; } = string.Empty;
        public bool AutoCreateTestCases { get; set; }
    }

    public class SauceLabsConfig
    {
        public string Username { get; set; } = string.Empty;
        public string AccessKey { get; set; } = string.Empty;
        public string Region { get; set; } = "us-west-1";
        public string TunnelIdentifier { get; set; } = string.Empty;
    }
}
