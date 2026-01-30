using Microsoft.Extensions.DependencyInjection;
using PlaywrightFramework.Core.Configuration;
using PlaywrightFramework.Core.Helpers;
using PlaywrightFramework.Core.Integrations;
using PlaywrightFramework.Core.Interfaces;
using PlaywrightFramework.Core.Logging;
using PlaywrightFramework.Core.Reporting;

namespace PlaywrightFramework.Core.Infrastructure
{
    /// <summary>
    /// Service container for dependency injection
    /// Manages all framework services and dependencies
    /// Follows Dependency Inversion Principle - depends on abstractions (interfaces)
    /// </summary>
    public class ServiceContainer
    {
        private static ServiceContainer? _instance;
        private static readonly object _lock = new();
        private readonly IServiceProvider _serviceProvider;
        private readonly IServiceCollection _services;

        private ServiceContainer()
        {
            _services = new ServiceCollection();
            ConfigureServices();
            _serviceProvider = _services.BuildServiceProvider();
        }

        public static ServiceContainer Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        _instance ??= new ServiceContainer();
                    }
                }
                return _instance;
            }
        }

        private void ConfigureServices()
        {
            // Register interfaces with their implementations
            // This follows Dependency Inversion Principle - depend on abstractions
            
            // Configuration - Singleton (shared across all tests)
            _services.AddSingleton<IConfigurationManager>(ConfigurationManager.Instance);
            _services.AddSingleton(ConfigurationManager.Instance); // Also register concrete type for backward compatibility

            // Logging - Singleton (single log file)
            _services.AddSingleton<ILogger>(Logger.Instance);
            _services.AddSingleton(Logger.Instance); // Also register concrete type for backward compatibility

            // Test Reporter - Singleton (single report)
            _services.AddSingleton<ITestReporter, ExtentReportHelper>();

            // Test Management Integration - Transient (new instance per test)
            _services.AddTransient<ITestManagementIntegration, ZephyrScaleHelper>();
            _services.AddTransient<ZephyrScaleHelper>(); // Also register concrete type for backward compatibility

            // Note: PlaywrightHelper and MockHandler are registered per test
            // as they depend on IPage which is created in test setup
        }

        /// <summary>
        /// Get a service instance from the container
        /// </summary>
        public T GetService<T>() where T : notnull
        {
            var service = _serviceProvider.GetService<T>();
            if (service == null)
            {
                throw new InvalidOperationException($"Service of type {typeof(T).Name} is not registered");
            }
            return service;
        }

        /// <summary>
        /// Get a required service instance from the container
        /// Throws exception if service is not found
        /// </summary>
        public T GetRequiredService<T>() where T : notnull
        {
            return _serviceProvider.GetRequiredService<T>();
        }

        /// <summary>
        /// Register a service instance (used for test-specific services like PlaywrightHelper)
        /// </summary>
        public void RegisterInstance<T>(T instance) where T : class
        {
            var newServices = new ServiceCollection();
            
            // Copy existing services
            foreach (var service in _services)
            {
                // Skip if we're replacing this service type
                if (service.ServiceType != typeof(T))
                {
                    newServices.Add(service);
                }
            }
            
            // Add new instance
            newServices.AddSingleton(instance);
            
            // Rebuild service provider (note: this is for per-test instances)
            var newProvider = newServices.BuildServiceProvider();
            typeof(ServiceContainer)
                .GetField("_serviceProvider", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.SetValue(this, newProvider);
        }

        /// <summary>
        /// Create a scoped container for test execution
        /// This allows test-specific service instances
        /// </summary>
        public IServiceScope CreateScope()
        {
            return _serviceProvider.CreateScope();
        }

        /// <summary>
        /// Reset the container (useful for test isolation)
        /// </summary>
        public static void Reset()
        {
            lock (_lock)
            {
                _instance = null;
            }
        }
    }
}
