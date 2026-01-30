# Extension Guide - Adding New Features

This guide shows you how to extend the framework with new features without modifying existing code, following **Open/Closed Principle**.

## Quick Reference

| Want to Add... | Steps | Files to Create/Modify |
|----------------|-------|----------------------|
| New Reporter | 1. Implement `ITestReporter`<br>2. Register in container | 1 new class, 1 line change |
| New Test Tool | 1. Implement `ITestManagementIntegration`<br>2. Register in container | 1 new class, 1 line change |
| New Logger | 1. Implement `ILogger`<br>2. Register in container | 1 new class, 1 line change |
| New Actions | 1. Extend `IPlaywrightActions`<br>2. Implement class | 1 interface, 1 class |
| New Config Source | 1. Extend `ConfigurationManager`<br>2. Override methods | 1 new class |

## Scenario 1: Add Allure Reporter

### Goal
Replace Extent Reports with Allure Reports (or use both!)

### Steps

**1. Install Allure Package**
```bash
dotnet add package Allure.NUnit
```

**2. Create Allure Implementation**
```csharp
// File: PlaywrightFramework.Core/Reporting/AllureReporter.cs
using Allure.NUnit;
using Allure.NUnit.Attributes;
using PlaywrightFramework.Core.Interfaces;

namespace PlaywrightFramework.Core.Reporting
{
    public class AllureReporter : ITestReporter
    {
        private readonly ILogger _logger;
        
        public AllureReporter(ILogger logger)
        {
            _logger = logger;
        }
        
        public void InitializeReport(string reportPath = "")
        {
            // Allure auto-initializes
            _logger.Info("Allure Reporter initialized");
        }
        
        public ExtentTest CreateTest(string testName, string? description = null)
        {
            // Allure uses attributes, return null or create wrapper
            return null!;
        }
        
        public void LogPass(string details)
        {
            AllureLifecycle.Instance.UpdateTestCase(x => x.status = Status.passed);
            _logger.Info($"[PASS] {details}");
        }
        
        public void LogFail(string details, string? stackTrace = null)
        {
            AllureLifecycle.Instance.UpdateTestCase(x => x.status = Status.failed);
            _logger.Error($"[FAIL] {details}");
        }
        
        public void LogFail(Exception ex)
        {
            LogFail(ex.Message, ex.StackTrace);
        }
        
        public void LogInfo(string details)
        {
            AllureLifecycle.Instance.UpdateTestCase(x => 
                x.steps.Add(new StepResult { name = details }));
            _logger.Info(details);
        }
        
        public void AttachScreenshot(string screenshotPath, string title = "Screenshot")
        {
            AllureLifecycle.Instance.AddAttachment(title, "image/png", screenshotPath);
        }
        
        public void FlushReport()
        {
            // Allure auto-flushes
            _logger.Info("Allure report flushed");
        }
        
        // Implement remaining ITestReporter methods...
    }
}
```

**3. Register in Container**
```csharp
// File: PlaywrightFramework.Core/Infrastructure/ServiceContainer.cs
private void ConfigureServices()
{
    // Existing services...
    
    // CHANGE THIS LINE:
    // _services.AddSingleton<ITestReporter, ExtentReportHelper>();
    _services.AddSingleton<ITestReporter, AllureReporter>();  // Use Allure!
}
```

**4. Tests Work Automatically!**
```csharp
[Test]
public async Task MyTest()
{
    Reporter.LogInfo("Test started");  // Now uses Allure!
    Reporter.LogPass("Test passed");   // Allure pass!
}
```

**Files Modified:** 1 new class, 1 line changed in ServiceContainer
**Existing Code Modified:** ZERO! ✅

---

## Scenario 2: Add TestRail Integration

### Goal
Add TestRail support alongside (or instead of) Zephyr Scale

### Steps

**1. Install TestRail Package**
```bash
dotnet add package TestRail.Api
```

**2. Create TestRail Implementation**
```csharp
// File: PlaywrightFramework.Core/Integrations/TestRailIntegration.cs
using PlaywrightFramework.Core.Interfaces;
using PlaywrightFramework.Core.Configuration;
using TestRail.Api;

namespace PlaywrightFramework.Core.Integrations
{
    public class TestRailIntegration : ITestManagementIntegration
    {
        private readonly ILogger _logger;
        private readonly IConfigurationManager _config;
        private readonly TestRailClient _client;
        
        public TestRailIntegration(ILogger logger, IConfigurationManager config)
        {
            _logger = logger;
            _config = config;
            
            var trConfig = _config.GetSection<TestRailConfig>("TestRail");
            _client = new TestRailClient(trConfig.BaseUrl, trConfig.Username, trConfig.ApiKey);
        }
        
        public async Task<string> CreateTestCycle(string cycleName, string? description = null)
        {
            _logger.Info($"Creating TestRail test run: {cycleName}");
            
            var run = await _client.AddRun(new Run
            {
                Name = cycleName,
                Description = description,
                ProjectId = 1  // From config
            });
            
            return run.Id.ToString();
        }
        
        public async Task<bool> UpdateTestExecution(string testCaseKey, string status, 
            string? comment = null, List<string>? attachments = null)
        {
            _logger.Info($"Updating TestRail case: {testCaseKey} with status: {status}");
            
            var result = await _client.AddResult(testCaseKey, new Result
            {
                StatusId = MapStatusToTestRail(status),
                Comment = comment
            });
            
            // Upload attachments
            if (attachments != null)
            {
                foreach (var attachment in attachments)
                {
                    await _client.AddAttachmentToResult(result.Id, attachment);
                }
            }
            
            return result != null;
        }
        
        public async Task<bool> UpdateTestExecutionInCycle(string cycleKey, string testCaseKey, 
            string status, string? comment = null)
        {
            return await UpdateTestExecution(testCaseKey, status, comment);
        }
        
        private int MapStatusToTestRail(string status)
        {
            return status.ToLower() switch
            {
                "pass" => 1,      // TestRail "Passed"
                "fail" => 5,      // TestRail "Failed"
                _ => 3            // TestRail "Untested"
            };
        }
    }
    
    public class TestRailConfig
    {
        public string BaseUrl { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string ApiKey { get; set; } = string.Empty;
        public int ProjectId { get; set; }
    }
}
```

**3. Create TestRail Attribute**
```csharp
// File: PlaywrightFramework.Core/Attributes/TestRailCaseAttribute.cs
using NUnit.Framework;

namespace PlaywrightFramework.Core.Attributes
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class TestRailCaseAttribute : PropertyAttribute
    {
        public TestRailCaseAttribute(string caseId) 
            : base("TestRailCaseId", caseId)
        {
            CaseId = caseId;
        }

        public string CaseId { get; }
    }
}
```

**4. Register in Container**
```csharp
// File: PlaywrightFramework.Core/Infrastructure/ServiceContainer.cs
private void ConfigureServices()
{
    // Existing services...
    
    // CHANGE THIS LINE:
    // _services.AddTransient<ITestManagementIntegration, ZephyrScaleHelper>();
    _services.AddTransient<ITestManagementIntegration, TestRailIntegration>();
}
```

**5. Update appsettings.json**
```json
{
  "TestRail": {
    "BaseUrl": "#{TestRailBaseUrl}#",
    "Username": "#{TestRailUsername}#",
    "ApiKey": "#{TestRailApiKey}#",
    "ProjectId": 1
  }
}
```

**6. Use in Tests**
```csharp
[Test]
[TestRailCase("C123")]
public async Task MyTest()
{
    // Automatic TestRail updates!
    Reporter.LogPass("Test passed");
}
```

**Files Added:** 2 new classes, config update
**Existing Code Modified:** 1 line in ServiceContainer ✅

---

## Scenario 3: Add Slack Notifications

### Goal
Send test results to Slack after execution

### Steps

**1. Create Interface**
```csharp
// File: PlaywrightFramework.Core/Interfaces/INotificationService.cs
namespace PlaywrightFramework.Core.Interfaces
{
    public interface INotificationService
    {
        Task SendTestStartNotification(string testName);
        Task SendTestCompleteNotification(string testName, string status, string? details = null);
        Task SendTestSuiteNotification(int total, int passed, int failed, int skipped);
    }
}
```

**2. Create Slack Implementation**
```csharp
// File: PlaywrightFramework.Core/Notifications/SlackNotificationService.cs
using PlaywrightFramework.Core.Interfaces;
using RestSharp;

namespace PlaywrightFramework.Core.Notifications
{
    public class SlackNotificationService : INotificationService
    {
        private readonly ILogger _logger;
        private readonly string _webhookUrl;
        private readonly RestClient _client;
        
        public SlackNotificationService(ILogger logger, IConfigurationManager config)
        {
            _logger = logger;
            _webhookUrl = config.GetValue("SlackWebhookUrl");
            _client = new RestClient();
        }
        
        public async Task SendTestCompleteNotification(string testName, string status, string? details = null)
        {
            var emoji = status == "Passed" ? ":white_check_mark:" : ":x:";
            var color = status == "Passed" ? "good" : "danger";
            
            var message = new
            {
                text = $"{emoji} Test: {testName}",
                attachments = new[]
                {
                    new
                    {
                        color = color,
                        fields = new[]
                        {
                            new { title = "Status", value = status, @short = true },
                            new { title = "Details", value = details ?? "N/A", @short = false }
                        }
                    }
                }
            };
            
            var request = new RestRequest(_webhookUrl, Method.Post);
            request.AddJsonBody(message);
            
            await _client.ExecuteAsync(request);
            _logger.Info($"Slack notification sent for test: {testName}");
        }
        
        public async Task SendTestSuiteNotification(int total, int passed, int failed, int skipped)
        {
            var message = new
            {
                text = ":memo: Test Suite Complete",
                attachments = new[]
                {
                    new
                    {
                        color = failed == 0 ? "good" : "warning",
                        fields = new[]
                        {
                            new { title = "Total", value = total.ToString(), @short = true },
                            new { title = "Passed", value = passed.ToString(), @short = true },
                            new { title = "Failed", value = failed.ToString(), @short = true },
                            new { title = "Skipped", value = skipped.ToString(), @short = true }
                        }
                    }
                }
            };
            
            var request = new RestRequest(_webhookUrl, Method.Post);
            request.AddJsonBody(message);
            
            await _client.ExecuteAsync(request);
        }
        
        public Task SendTestStartNotification(string testName)
        {
            // Optional: notify on start
            return Task.CompletedTask;
        }
    }
}
```

**3. Register in Container**
```csharp
// File: PlaywrightFramework.Core/Infrastructure/ServiceContainer.cs
private void ConfigureServices()
{
    // Existing services...
    
    // ADD THIS LINE:
    _services.AddSingleton<INotificationService, SlackNotificationService>();
}
```

**4. Use in BaseTest**
```csharp
// File: PlaywrightFramework.Core/Base/BaseTest.cs
public abstract class BaseTest
{
    // Add property
    protected INotificationService? Notifications { get; private set; }
    
    [OneTimeSetUp]
    public virtual void OneTimeSetup()
    {
        // Existing setup...
        
        // ADD THIS:
        Notifications = ServiceContainer.Instance.GetService<INotificationService>();
    }
    
    [TearDown]
    public async Task TearDown()
    {
        // Existing teardown...
        
        // ADD THIS:
        await Notifications?.SendTestCompleteNotification(
            TestContext.Current.CurrentTestName ?? "Unknown",
            testStatusString,
            errorMessage);
    }
}
```

**5. Use in Tests (Optional)**
```csharp
[Test]
public async Task ImportantTest()
{
    // Custom notification
    await Notifications?.SendTestStartNotification("ImportantTest");
    
    // Test logic...
}
```

**Files Added:** 1 interface, 1 implementation
**Files Modified:** ServiceContainer (1 line), BaseTest (optional) ✅

---

## Scenario 4: Add Database Validation

### Goal
Validate database state during tests

### Steps

**1. Create Interface**
```csharp
// File: PlaywrightFramework.Core/Interfaces/IDatabaseService.cs
namespace PlaywrightFramework.Core.Interfaces
{
    public interface IDatabaseService
    {
        Task<T?> QuerySingleAsync<T>(string query, object? parameters = null);
        Task<List<T>> QueryAsync<T>(string query, object? parameters = null);
        Task<int> ExecuteAsync(string command, object? parameters = null);
        Task<bool> ExistsAsync(string table, string whereClause, object? parameters = null);
    }
}
```

**2. Create Implementation**
```csharp
// File: PlaywrightFramework.Core/Database/DatabaseService.cs
using Dapper;
using System.Data.SqlClient;
using PlaywrightFramework.Core.Interfaces;

namespace PlaywrightFramework.Core.Database
{
    public class DatabaseService : IDatabaseService
    {
        private readonly string _connectionString;
        private readonly ILogger _logger;
        
        public DatabaseService(ILogger logger, IConfigurationManager config)
        {
            _logger = logger;
            _connectionString = config.GetValue("DatabaseConnectionString");
        }
        
        public async Task<T?> QuerySingleAsync<T>(string query, object? parameters = null)
        {
            _logger.Info($"Executing query: {query}");
            using var connection = new SqlConnection(_connectionString);
            return await connection.QuerySingleOrDefaultAsync<T>(query, parameters);
        }
        
        public async Task<List<T>> QueryAsync<T>(string query, object? parameters = null)
        {
            _logger.Info($"Executing query: {query}");
            using var connection = new SqlConnection(_connectionString);
            var result = await connection.QueryAsync<T>(query, parameters);
            return result.ToList();
        }
        
        public async Task<int> ExecuteAsync(string command, object? parameters = null)
        {
            _logger.Info($"Executing command: {command}");
            using var connection = new SqlConnection(_connectionString);
            return await connection.ExecuteAsync(command, parameters);
        }
        
        public async Task<bool> ExistsAsync(string table, string whereClause, object? parameters = null)
        {
            var query = $"SELECT COUNT(1) FROM {table} WHERE {whereClause}";
            var count = await QuerySingleAsync<int>(query, parameters);
            return count > 0;
        }
    }
}
```

**3. Register and Use**
```csharp
// Register
_services.AddSingleton<IDatabaseService, DatabaseService>();

// Use in tests
[Test]
public async Task Test_DatabaseValidation()
{
    var db = GetService<IDatabaseService>();
    
    // Perform UI action
    await PlaywrightHelper!.ClickAsync("#submit");
    
    // Validate in database
    var exists = await db.ExistsAsync("Orders", "OrderId = @id", new { id = 123 });
    Assert.That(exists, Is.True, "Order should be created in database");
}
```

---

## Best Practices

### ✅ DO

1. **Create interfaces first**
   ```csharp
   public interface IMyNewService { }
   ```

2. **Implement the interface**
   ```csharp
   public class MyNewService : IMyNewService { }
   ```

3. **Register in container**
   ```csharp
   _services.AddSingleton<IMyNewService, MyNewService>();
   ```

4. **Use via dependency injection**
   ```csharp
   var service = GetService<IMyNewService>();
   ```

### ❌ DON'T

1. **Don't create concrete dependencies directly**
   ```csharp
   var service = new MyNewService();  // Bad!
   ```

2. **Don't modify existing classes**
   ```csharp
   // Don't add methods to PlaywrightHelper
   // Create new interface/class instead
   ```

3. **Don't use static methods (except singletons)**
   ```csharp
   MyService.DoSomething();  // Bad!
   ```

## Summary

Adding features is simple:
1. Create interface (if needed)
2. Create implementation
3. Register in ServiceContainer
4. Use via GetService<T>()

**No existing code modified! Perfect Open/Closed Principle! ✅**
