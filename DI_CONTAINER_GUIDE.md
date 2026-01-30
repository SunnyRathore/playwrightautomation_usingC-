# Dependency Injection Container Guide

## Overview

The framework uses **Microsoft.Extensions.DependencyInjection** to manage all services and dependencies. This provides clean separation of concerns, testability, and easy service management.

## Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                    ServiceContainer                         │
│                     (Singleton)                             │
│                                                             │
│  ┌──────────────────────────────────────────────────────┐  │
│  │  Registered Services:                                │  │
│  │  - ConfigurationManager (Singleton)                  │  │
│  │  - Logger (Singleton)                                │  │
│  │  - ZephyrScaleHelper (Transient)                     │  │
│  │  - ExtentReportHelper (Singleton)                    │  │
│  └──────────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────────┐
│                       BaseTest                              │
│                  (in Core Project)                          │
│                                                             │
│  Services accessed via:                                     │
│  - GetService<T>() method                                   │
│  - Injected in constructor or setup                         │
│                                                             │
│  Test-specific instances in TestContext:                    │
│  - Playwright, Browser, Page (per test)                     │
│  - PlaywrightHelper, MockHandler (per test)                │
└─────────────────────────────────────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────────┐
│                    Your Test Classes                        │
│                  (in Tests Project)                         │
│                                                             │
│  - Inherit from BaseTest                                    │
│  - Access all framework services                            │
│  - Focus on test logic only                                 │
└─────────────────────────────────────────────────────────────┘
```

## Key Components

### 1. ServiceContainer

**Location**: `PlaywrightFramework.Core/Infrastructure/ServiceContainer.cs`

The central DI container that manages all framework services.

```csharp
// Singleton instance
var container = ServiceContainer.Instance;

// Get a service
var logger = container.GetRequiredService<Logger>();
var config = container.GetRequiredService<ConfigurationManager>();
```

**Registered Services:**

| Service | Lifetime | Purpose |
|---------|----------|---------|
| ConfigurationManager | Singleton | Configuration and secrets management |
| Logger | Singleton | Logging functionality |
| ZephyrScaleHelper | Transient | Zephyr Scale integration |
| ExtentReportHelper | Singleton | Report generation |

### 2. TestContext

**Location**: `PlaywrightFramework.Core/Infrastructure/TestContext.cs`

Thread-local storage for test-specific instances that are created per test.

```csharp
// Access current test context
var context = TestContext.Current;

// Available properties
context.Page              // Current page
context.Playwright        // Playwright instance
context.Browser           // Browser instance
context.PlaywrightHelper  // Helper instance
context.MockHandler       // Mock handler instance
context.CurrentTestName   // Test name
context.Screenshots       // Screenshot paths
```

**Why TestContext?**
- Test instances (Page, Browser) cannot be in DI container (they're per-test)
- Thread-local ensures parallel test isolation
- Automatic cleanup between tests

### 3. BaseTest (Now in Core)

**Location**: `PlaywrightFramework.Core/Base/BaseTest.cs`

Base class for all tests with DI integration.

```csharp
public abstract class BaseTest
{
    // Services from DI Container
    protected Logger Logger { get; private set; }
    protected ConfigurationManager Config { get; private set; }
    protected ZephyrScaleHelper? ZephyrHelper { get; private set; }

    // Test-specific from TestContext
    protected IPage? Page => TestContext.Current.Page;
    protected PlaywrightHelper? PlaywrightHelper => TestContext.Current.PlaywrightHelper;
    protected MockHandler? MockHandler => TestContext.Current.MockHandler;

    // Get additional services
    protected T GetService<T>() where T : notnull
    {
        return ServiceContainer.Instance.GetRequiredService<T>();
    }
}
```

## Usage Examples

### Example 1: Basic Test

```csharp
using NUnit.Framework;
using PlaywrightFramework.Core.Base;
using PlaywrightFramework.Core.Reporting;

namespace MyTests
{
    [TestFixture]
    public class LoginTests : BaseTest
    {
        [Test]
        public async Task Test_Login()
        {
            // Services are auto-injected by BaseTest
            Logger.Info("Starting login test");
            
            // Config is available
            var baseUrl = Config.GetEnvironmentUrl();
            
            // PlaywrightHelper is auto-created
            await PlaywrightHelper!.NavigateAsync(baseUrl);
            await PlaywrightHelper.FillAsync("#username", "user");
            await PlaywrightHelper.ClickAsync("#login");
            
            ExtentReportHelper.LogPass("Login successful");
        }
    }
}
```

### Example 2: Accessing Services from Container

```csharp
[Test]
public async Task Test_WithCustomService()
{
    // Access any registered service
    var logger = GetService<Logger>();
    var config = GetService<ConfigurationManager>();
    
    logger.Info("Custom service access example");
    
    var testSettings = config.GetTestSettings();
    ExtentReportHelper.LogInfo($"Browser: {testSettings.Browser}");
    
    // Continue with test logic
    await PlaywrightHelper!.NavigateAsync("https://example.com");
}
```

### Example 3: Overriding Setup for Custom Behavior

```csharp
[TestFixture]
public class CustomSetupTests : BaseTest
{
    protected override async Task InitializePlaywright()
    {
        // Call base implementation
        await base.InitializePlaywright();
        
        // Add custom initialization
        Logger.Info("Custom playwright setup");
        
        // Set custom viewport
        await Page!.SetViewportSizeAsync(1366, 768);
    }

    [Test]
    public async Task Test_WithCustomSetup()
    {
        // Your test with custom setup
        await PlaywrightHelper!.NavigateAsync("https://example.com");
    }
}
```

### Example 4: Multiple Test Classes Sharing Services

```csharp
// All these classes share the same service instances
[TestFixture]
public class SmokeTests : BaseTest { }

[TestFixture]
public class RegressionTests : BaseTest { }

[TestFixture]
public class APITests : BaseTest { }

// They all get:
// - Same Logger instance
// - Same ConfigurationManager instance
// - Same ExtentReportHelper instance
// But different Page, Browser instances (per test)
```

## Service Lifetimes

### Singleton Services
**Created once, shared across all tests**

- ConfigurationManager
- Logger
- ExtentReportHelper

**Benefits:**
- Configuration loaded once
- Single log file
- Single report file
- Efficient resource usage

### Transient Services
**New instance per request**

- ZephyrScaleHelper

**Benefits:**
- Fresh instance for each test
- No shared state issues

### Per-Test Instances (TestContext)
**Created per test execution**

- Playwright
- Browser
- Page
- PlaywrightHelper
- MockHandler

**Benefits:**
- Complete test isolation
- Parallel execution safe
- No cross-test contamination

## How It Works

### 1. Container Initialization

```csharp
// ServiceContainer.cs
private void ConfigureServices()
{
    _services.AddSingleton(ConfigurationManager.Instance);
    _services.AddSingleton(Logger.Instance);
    _services.AddTransient<ZephyrScaleHelper>();
    _services.AddSingleton<ExtentReportHelper>();
}
```

### 2. BaseTest Setup Flow

```
[OneTimeSetUp]
    │
    ├─→ Get Logger from container
    ├─→ Get ConfigurationManager from container
    └─→ Initialize ExtentReport
         
[SetUp] (Per Test)
    │
    ├─→ Reset TestContext
    ├─→ Create Playwright, Browser, Page
    ├─→ Create PlaywrightHelper with Page
    ├─→ Create MockHandler with Page
    ├─→ Store in TestContext.Current
    └─→ Get ZephyrHelper if needed
         
[Test Execution]
    │
    ├─→ Access services via properties
    ├─→ Access Page/Helpers via TestContext
    └─→ Test logic executes
         
[TearDown] (Per Test)
    │
    ├─→ Screenshot on failure
    ├─→ Update reports
    ├─→ Close browser
    └─→ Reset TestContext
```

### 3. Thread Safety in Parallel Execution

```csharp
// Each test thread has its own TestContext
private static readonly ThreadLocal<TestContext> _threadLocalContext = new();

public static TestContext Current
{
    get
    {
        if (_threadLocalContext.Value == null)
        {
            _threadLocalContext.Value = new TestContext();
        }
        return _threadLocalContext.Value;
    }
}
```

**Result:**
- Test A (Thread 1) → TestContext A → Page A, Browser A
- Test B (Thread 2) → TestContext B → Page B, Browser B
- No interference between tests

## Benefits of This Architecture

### ✅ Separation of Concerns
- Core project: Framework logic
- Test project: Test implementation only
- Clear boundaries

### ✅ Testability
- Easy to mock services
- Easy to inject test doubles
- Unit testable components

### ✅ Maintainability
- Single place to manage services
- Easy to add new services
- Easy to modify service lifetimes

### ✅ Parallel Execution Safe
- Singleton services are thread-safe
- Test instances are thread-local
- No shared mutable state

### ✅ Flexibility
- Override setup/teardown methods
- Access any service via GetService<T>()
- Extend with custom services

## Adding New Services

### Step 1: Register in ServiceContainer

```csharp
// ServiceContainer.cs
private void ConfigureServices()
{
    // ... existing services
    
    // Add your service
    _services.AddSingleton<IMyService, MyService>();
    // or
    _services.AddTransient<MyCustomHelper>();
}
```

### Step 2: Access in Tests

```csharp
[Test]
public async Task Test_WithCustomService()
{
    var myService = GetService<IMyService>();
    myService.DoSomething();
}
```

### Step 3: (Optional) Add Property to BaseTest

```csharp
// BaseTest.cs
protected IMyService MyService { get; private set; } = null!;

[OneTimeSetUp]
public virtual void OneTimeSetup()
{
    // ... existing code
    MyService = GetService<IMyService>();
}
```

## Common Patterns

### Pattern 1: Service with Dependencies

```csharp
public class MyService
{
    private readonly Logger _logger;
    private readonly ConfigurationManager _config;
    
    public MyService()
    {
        // Get dependencies from container
        _logger = ServiceContainer.Instance.GetRequiredService<Logger>();
        _config = ServiceContainer.Instance.GetRequiredService<ConfigurationManager>();
    }
}
```

### Pattern 2: Lazy Service Initialization

```csharp
private ZephyrScaleHelper? _zephyrHelper;
protected ZephyrScaleHelper ZephyrHelper
{
    get
    {
        if (_zephyrHelper == null)
        {
            _zephyrHelper = GetService<ZephyrScaleHelper>();
        }
        return _zephyrHelper;
    }
}
```

### Pattern 3: Test-Specific Service Override

```csharp
[Test]
public async Task Test_WithMockLogger()
{
    // Create mock logger
    var mockLogger = new MockLogger();
    
    // Register instance (for this test only)
    ServiceContainer.Instance.RegisterInstance(mockLogger);
    
    // Use it
    var logger = GetService<Logger>();
    // logger is now mockLogger
}
```

## Troubleshooting

### Issue: Service not found
```
InvalidOperationException: Service of type X is not registered
```

**Solution**: Register service in ServiceContainer.ConfigureServices()

### Issue: Service is null
```
NullReferenceException when accessing service
```

**Solution**: 
- Ensure service is registered
- Check service lifetime (Singleton vs Transient)
- Verify OneTimeSetUp is called

### Issue: Services not isolated between tests
```
Tests interfering with each other
```

**Solution**: 
- Use Transient lifetime for stateful services
- Store test-specific instances in TestContext
- Reset state in [SetUp] or [TearDown]

## Best Practices

1. **Use Singleton for stateless services** (Logger, Config)
2. **Use Transient for stateful services** (Helpers with state)
3. **Use TestContext for test-specific instances** (Page, Browser)
4. **Access services via GetService<T>()** for flexibility
5. **Don't create services manually** - let the container manage them
6. **Register dependencies once** in ServiceContainer
7. **Use thread-local for parallel execution** (TestContext pattern)

---

This DI architecture provides a clean, maintainable, and scalable foundation for your test automation framework!
