# SOLID Principles Implementation Guide

## Overview

This framework is built following **SOLID principles** to ensure maximum extensibility, maintainability, and testability. Every major component adheres to these principles, making it easy to add new features without modifying existing code.

## The Five SOLID Principles

### 1. Single Responsibility Principle (SRP)
**"A class should have one, and only one, reason to change"**

#### Implementation in Framework:

**✅ Logger** (`Core/Logging/Logger.cs`)
- **Single Responsibility**: Logging only
- Does NOT handle configuration, reporting, or test management
- Focused interface: `ILogger` with logging methods only

**✅ ConfigurationManager** (`Core/Configuration/ConfigurationManager.cs`)
- **Single Responsibility**: Configuration management only
- Does NOT handle logging, reporting, or test execution
- Focused on loading and providing configuration data

**✅ PlaywrightHelper** (`Core/Helpers/PlaywrightHelper.cs`)
- **Single Responsibility**: Page interactions only
- Does NOT handle logging logic (delegates to ILogger)
- Does NOT handle screenshots separately (focused on actions)

**✅ MockHandler** (`Core/Helpers/MockHandler.cs`)
- **Single Responsibility**: Request/response mocking only
- Does NOT handle page interactions or configuration
- Focused on network interception

**✅ TestContext** (`Core/Infrastructure/TestContext.cs`)
- **Single Responsibility**: Test state management only
- Does NOT handle service registration or test execution
- Simply holds test-specific instances

### 2. Open/Closed Principle (OCP)
**"Software entities should be open for extension, closed for modification"**

#### Implementation in Framework:

**✅ BaseTest** (`Core/Base/BaseTest.cs`)
```csharp
// OPEN for extension via inheritance
public abstract class BaseTest
{
    // Virtual methods can be overridden
    protected virtual async Task InitializePlaywright() { }
    protected virtual async Task InitializeHelpers() { }
    
    // Can extend without modifying base class
}

// Example: Extend for mobile testing
public class MobileBaseTest : BaseTest
{
    protected override async Task InitializePlaywright()
    {
        await base.InitializePlaywright();
        // Add mobile-specific setup
        await Page!.SetViewportSizeAsync(375, 667);
    }
}

// Base class remains CLOSED - no modification needed!
```

**✅ Service Container** (`Core/Infrastructure/ServiceContainer.cs`)
```csharp
// OPEN for extension - add new services
private void ConfigureServices()
{
    // Existing services
    _services.AddSingleton<ILogger>(Logger.Instance);
    _services.AddSingleton<IConfigurationManager>(ConfigurationManager.Instance);
    
    // NEW service - just add, no modification to existing code
    _services.AddSingleton<ICustomService, CustomService>();
}
```

**✅ Interfaces**
- All interfaces are OPEN for implementation
- Can create new implementations without changing interface
- Example: Create `AllureReporter : ITestReporter`

### 3. Liskov Substitution Principle (LSP)
**"Derived classes must be substitutable for their base classes"**

#### Implementation in Framework:

**✅ ILogger Implementations**
```csharp
// Base interface
ILogger logger = Logger.Instance;

// Can substitute with any ILogger implementation
ILogger customLogger = new CustomLogger();
ILogger consoleLogger = new ConsoleLogger();

// All work the same way - perfect substitution
logger.Info("Message");
customLogger.Info("Message");
consoleLogger.Info("Message");
```

**✅ ITestReporter Implementations**
```csharp
// Current implementation
ITestReporter reporter = new ExtentReportHelper();

// Can substitute with Allure
ITestReporter reporter = new AllureReporter();

// Can substitute with custom reporter
ITestReporter reporter = new CustomReporter();

// All follow same contract - perfect substitution
reporter.LogPass("Test passed");
reporter.AttachScreenshot(path, "Screenshot");
```

**✅ BaseTest Inheritance**
```csharp
// Any test class can substitute BaseTest
BaseTest test1 = new LoginTests();
BaseTest test2 = new APITests();
BaseTest test3 = new MobileTests();

// All behave as BaseTest - perfect substitution
await test1.Setup();
await test2.Setup();
await test3.Setup();
```

### 4. Interface Segregation Principle (ISP)
**"Clients should not be forced to depend on interfaces they don't use"**

#### Implementation in Framework:

**✅ Focused Interfaces** - NO "Fat Interfaces"

```csharp
// ❌ BAD - Fat Interface (violates ISP)
public interface IFramework
{
    // Logging
    void Log(string message);
    
    // Configuration
    string GetConfig(string key);
    
    // Reporting
    void CreateReport();
    
    // Test Management
    void UpdateTestCase(string id);
    
    // Page Actions
    Task ClickAsync(string selector);
}

// ✅ GOOD - Segregated Interfaces (follows ISP)
public interface ILogger
{
    void Info(string message);
    void Error(string message);
}

public interface IConfigurationManager
{
    string GetValue(string key);
    TestSettings GetTestSettings();
}

public interface ITestReporter
{
    void LogPass(string details);
    void LogFail(string details);
}

public interface IPlaywrightActions
{
    Task ClickAsync(string selector);
    Task FillAsync(string selector, string value);
}
```

**✅ Clients Use Only What They Need**
```csharp
// Test only needs logging
public class SimpleTest
{
    private readonly ILogger _logger;
    
    public SimpleTest(ILogger logger)
    {
        _logger = logger;  // Only depends on ILogger
    }
}

// Test needs both logging and reporting
public class AdvancedTest
{
    private readonly ILogger _logger;
    private readonly ITestReporter _reporter;
    
    public AdvancedTest(ILogger logger, ITestReporter reporter)
    {
        _logger = logger;      // Depends on ILogger
        _reporter = reporter;  // Depends on ITestReporter
    }
}
```

### 5. Dependency Inversion Principle (DIP)
**"Depend on abstractions, not concretions"**

#### Implementation in Framework:

**✅ BaseTest Depends on Interfaces**
```csharp
public abstract class BaseTest
{
    // ❌ BAD - Depends on concrete classes
    // protected Logger Logger { get; set; }
    // protected ExtentReportHelper Reporter { get; set; }
    // protected ZephyrScaleHelper TestManagement { get; set; }
    
    // ✅ GOOD - Depends on interfaces (abstractions)
    protected ILogger Logger { get; private set; }
    protected ITestReporter Reporter { get; private set; }
    protected ITestManagementIntegration? TestManagement { get; private set; }
    
    // High-level module (BaseTest) depends on abstraction (ILogger)
    // not on low-level module (Logger implementation)
}
```

**✅ Service Container Injects Interfaces**
```csharp
private void ConfigureServices()
{
    // Register interface → implementation mapping
    _services.AddSingleton<ILogger>(Logger.Instance);
    _services.AddSingleton<IConfigurationManager>(ConfigurationManager.Instance);
    _services.AddSingleton<ITestReporter, ExtentReportHelper>();
    _services.AddTransient<ITestManagementIntegration, ZephyrScaleHelper>();
}

// Tests receive interfaces, not concrete types
public BaseTest()
{
    Logger = GetService<ILogger>();           // Interface
    Config = GetService<IConfigurationManager>();  // Interface
    Reporter = GetService<ITestReporter>();   // Interface
}
```

**✅ Easy to Swap Implementations**
```csharp
// Change from Extent to Allure - just change one line!
_services.AddSingleton<ITestReporter, AllureReporter>();  // Changed!

// Change from Zephyr to TestRail - just change one line!
_services.AddTransient<ITestManagementIntegration, TestRailIntegration>();  // Changed!

// Tests don't change at all - they depend on interfaces!
```

## Real-World Extension Examples

### Example 1: Adding a New Reporter (Allure)

**Step 1: Create Implementation**
```csharp
using PlaywrightFramework.Core.Interfaces;

public class AllureReporter : ITestReporter
{
    public void InitializeReport(string reportPath = "")
    {
        // Allure-specific initialization
    }
    
    public void LogPass(string details)
    {
        // Allure-specific pass logging
    }
    
    public void LogFail(string details, string? stackTrace = null)
    {
        // Allure-specific fail logging
    }
    
    // Implement all ITestReporter methods...
}
```

**Step 2: Register in Container**
```csharp
// ServiceContainer.cs
private void ConfigureServices()
{
    // Just change this line!
    _services.AddSingleton<ITestReporter, AllureReporter>();  // Was ExtentReportHelper
}
```

**Step 3: Use in Tests** - NO CHANGES NEEDED!
```csharp
[Test]
public async Task MyTest()
{
    Reporter.LogInfo("Test started");  // Now uses Allure!
    // All existing tests work without modification!
}
```

**SOLID Principles Applied:**
- ✅ **OCP**: Extended with new reporter without modifying existing code
- ✅ **LSP**: AllureReporter substitutes ExtentReportHelper perfectly
- ✅ **DIP**: Tests depend on ITestReporter, not concrete implementation

### Example 2: Adding TestRail Integration

**Step 1: Create Implementation**
```csharp
using PlaywrightFramework.Core.Interfaces;

public class TestRailIntegration : ITestManagementIntegration
{
    public async Task<string> CreateTestCycle(string cycleName, string? description = null)
    {
        // TestRail API implementation
        return "TR-123";
    }
    
    public async Task<bool> UpdateTestExecution(string testCaseKey, string status, 
        string? comment = null, List<string>? attachments = null)
    {
        // TestRail API implementation
        return true;
    }
    
    // Implement all ITestManagementIntegration methods...
}
```

**Step 2: Register in Container**
```csharp
// ServiceContainer.cs
private void ConfigureServices()
{
    // Just change this line!
    _services.AddTransient<ITestManagementIntegration, TestRailIntegration>();
}
```

**Step 3: Use Attribute**
```csharp
// Create new attribute for TestRail
[AttributeUsage(AttributeTargets.Method)]
public class TestRailCaseAttribute : PropertyAttribute
{
    public TestRailCaseAttribute(string caseId) 
        : base("TestRailCaseId", caseId) { }
}

// Use in tests
[Test]
[TestRailCase("C123")]
public async Task MyTest()
{
    // Automatic TestRail updates!
}
```

**SOLID Principles Applied:**
- ✅ **SRP**: TestRail has single responsibility
- ✅ **OCP**: Added new integration without modifying framework
- ✅ **ISP**: Uses only needed ITestManagementIntegration methods
- ✅ **DIP**: Tests depend on interface, not concrete TestRail class

### Example 3: Adding Custom Page Actions

**Step 1: Extend Interface (if needed)**
```csharp
// If new methods needed, create extended interface
public interface IAdvancedPlaywrightActions : IPlaywrightActions
{
    Task DragAndDropAsync(string source, string target);
    Task UploadFileAsync(string selector, string filePath);
    Task SwitchToFrameAsync(string frameSelector);
}
```

**Step 2: Create Implementation**
```csharp
public class AdvancedPlaywrightHelper : PlaywrightHelper, IAdvancedPlaywrightActions
{
    public AdvancedPlaywrightHelper(IPage page) : base(page) { }
    
    public async Task DragAndDropAsync(string source, string target)
    {
        Logger.Info($"Drag and drop from {source} to {target}");
        // Implementation
    }
    
    public async Task UploadFileAsync(string selector, string filePath)
    {
        Logger.Info($"Uploading file {filePath} to {selector}");
        // Implementation
    }
    
    public async Task SwitchToFrameAsync(string frameSelector)
    {
        Logger.Info($"Switching to frame {frameSelector}");
        // Implementation
    }
}
```

**Step 3: Use in Tests**
```csharp
// Override in BaseTest if needed for all tests
protected override async Task InitializeHelpers()
{
    if (TestContext.Current.Page != null)
    {
        TestContext.Current.PlaywrightHelper = new AdvancedPlaywrightHelper(TestContext.Current.Page);
    }
    await base.InitializeHelpers();
}

// Or use in specific test
[Test]
public async Task Test_FileUpload()
{
    var advancedHelper = (IAdvancedPlaywrightActions)PlaywrightHelper!;
    await advancedHelper.UploadFileAsync("#file-input", "test.pdf");
}
```

**SOLID Principles Applied:**
- ✅ **OCP**: Extended without modifying PlaywrightHelper
- ✅ **LSP**: AdvancedPlaywrightHelper substitutes PlaywrightHelper
- ✅ **ISP**: New interface only for advanced features

## Benefits of SOLID Implementation

### 1. Easy to Add New Features
```
Want a new reporter? → Implement ITestReporter → Register in container → Done!
Want a new test tool? → Implement ITestManagementIntegration → Register → Done!
Want new actions? → Extend IPlaywrightActions → Implement → Use!
```

### 2. Easy to Swap Implementations
```
Using Extent? → Switch to Allure → Change 1 line → All tests work!
Using Zephyr? → Switch to TestRail → Change 1 line → All tests work!
Using Chromium? → Switch to Firefox → Change config → All tests work!
```

### 3. Easy to Test
```csharp
// Mock any interface for testing
var mockLogger = new Mock<ILogger>();
var mockReporter = new Mock<ITestReporter>();

var test = new MyTest(mockLogger.Object, mockReporter.Object);
```

### 4. Easy to Maintain
```
Bug in logger? → Fix Logger class → No other changes needed!
Bug in reporter? → Fix Reporter class → No other changes needed!
New requirement? → Add new implementation → Existing code untouched!
```

### 5. Easy to Understand
```
Clear interfaces → Know what each component does
Single responsibility → Each class has one job
Dependency injection → Clear dependencies
```

## Anti-Patterns Avoided

### ❌ Tight Coupling
```csharp
// BAD - Tightly coupled
public class BaseTest
{
    private Logger logger = new Logger();  // Concrete dependency
    private ExtentReportHelper reporter = new ExtentReportHelper();  // Concrete
}
```

### ✅ Loose Coupling
```csharp
// GOOD - Loosely coupled
public class BaseTest
{
    protected ILogger Logger { get; set; }  // Abstraction
    protected ITestReporter Reporter { get; set; }  // Abstraction
}
```

### ❌ God Object
```csharp
// BAD - One class does everything
public class TestFramework
{
    public void Log() { }
    public void Configure() { }
    public void Report() { }
    public void UpdateTestManagement() { }
    public void ClickElement() { }
    // Violates SRP!
}
```

### ✅ Focused Classes
```csharp
// GOOD - Each class has one responsibility
public class Logger : ILogger { }
public class ConfigurationManager : IConfigurationManager { }
public class ExtentReportHelper : ITestReporter { }
public class ZephyrScaleHelper : ITestManagementIntegration { }
public class PlaywrightHelper : IPlaywrightActions { }
```

## Summary

This framework follows **SOLID principles** rigorously:

| Principle | Implementation | Benefit |
|-----------|---------------|---------|
| **SRP** | Focused classes/interfaces | Easy to maintain |
| **OCP** | Virtual methods, interfaces | Easy to extend |
| **LSP** | Interface implementations | Easy to substitute |
| **ISP** | Segregated interfaces | No unnecessary dependencies |
| **DIP** | Depend on abstractions | Easy to swap implementations |

**Result:** A framework that is:
- ✅ Easy to extend with new features
- ✅ Easy to modify without breaking existing code
- ✅ Easy to test with mocks and stubs
- ✅ Easy to maintain over time
- ✅ Professional and scalable

---

**Remember:** When adding new features, always ask:
1. Does it have a single responsibility? (SRP)
2. Can I extend without modifying existing code? (OCP)
3. Can it substitute its base/interface? (LSP)
4. Does it depend only on what it needs? (ISP)
5. Does it depend on abstractions, not concretions? (DIP)

If yes to all → You're following SOLID! 🎯
