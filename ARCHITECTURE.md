# Enterprise Playwright .NET Framework - Architecture Overview

## Overview

This is a production-ready, enterprise-level UI automation framework built with Playwright .NET that includes all the requested capabilities.

## ✅ Implemented Features

### 1. **Zephyr Scale Test Execution Status Update**
- **Location**: `PlaywrightFramework.Core/Integrations/ZephyrScaleHelper.cs`
- **Features**:
  - Automatic test execution status updates
  - Test cycle creation and management
  - Screenshot and attachment upload to Zephyr
  - JWT-based authentication
  - Configurable via secrets/environment variables
- **Usage**: Add `[ZephyrTestCase("TEST-001")]` attribute to tests

### 2. **Extent Reporting**
- **Location**: `PlaywrightFramework.Core/Reporting/ExtentReportHelper.cs`
- **Features**:
  - Rich HTML reports with Dark theme
  - Screenshot attachments
  - Test categorization and filtering
  - Pass/Fail/Skip statistics
  - Execution timeline
  - Author and device assignment
- **Output**: `reports/extent-report-{timestamp}.html`

### 3. **Custom Playwright Methods with Logging**
- **Location**: `PlaywrightFramework.Core/Helpers/PlaywrightHelper.cs`
- **Features**:
  - All standard Playwright actions wrapped with logging
  - Automatic screenshot on failure
  - Descriptive logging for each action
  - Error handling and recovery
- **Methods**:
  - NavigateAsync, ClickAsync, FillAsync
  - GetTextAsync, IsVisibleAsync, WaitForSelectorAsync
  - GetElementAsync, SelectOptionAsync, PressKeyAsync
  - TakeScreenshotAsync, EvaluateAsync

### 4. **SauceLabs Integration via YAML**
- **Location**: `.sauce/config.yml`
- **Features**:
  - Complete SauceLabs configuration
  - Multi-browser support (Chromium, Firefox, WebKit)
  - Parallel execution on cloud
  - Artifact download (reports, screenshots, videos)
  - Platform and resolution configuration
- **Execution**: `saucectl run`

### 5. **Parallel Test Execution**
- **Location**: `.runsettings` and BaseTest setup
- **Features**:
  - NUnit parallel execution support
  - Configurable worker count
  - Thread-safe Extent reporting
  - Isolated browser contexts per test
- **Configuration**:
  - `.runsettings`: NumberOfTestWorkers
  - Test attribute: `[Parallelizable(ParallelScope.All)]`

### 6. **Request/Response Mocking**
- **Location**: `PlaywrightFramework.Core/Helpers/MockHandler.cs`
- **Features**:
  - Mock API responses with custom data
  - Block specific requests (e.g., analytics)
  - Add delays to simulate network conditions
  - Intercept and modify requests/responses
  - Request/response logging
  - Wait for specific API calls
- **Usage Examples**:
  ```csharp
  await MockHandler.AddMockRoute("**/api/data", mockData);
  await MockHandler.BlockRequest("**/analytics/**");
  await MockHandler.AddDelayToRoute("**/api/slow", 2000);
  ```

### 7. **Separate Core and Test Projects**
- **Core Project**: `PlaywrightFramework.Core`
  - Framework utilities and helpers
  - Configuration management
  - Integrations (Zephyr, reporting)
  - No test dependencies
  - Reusable across multiple test projects
  
- **Test Project**: `PlaywrightFramework.Tests`
  - Test implementations
  - References Core project
  - NUnit test framework
  - Test-specific configurations

### 8. **Secrets Management with appsettings.json**
- **Location**: 
  - `ConfigurationManager.cs` - Configuration loader
  - `appsettings.json` - Settings with token placeholders
  - User Secrets - Local development secrets
  
- **How it Works**:
  1. **Local Development**: Secrets stored in User Secrets
     ```bash
     dotnet user-secrets set "EnvironmentName" "DEV"
     dotnet user-secrets set "ZephyrAccessKey" "key"
     ```
  
  2. **Token Replacement**: `appsettings.json` uses tokens
     ```json
     "Environment": "#{EnvironmentName}#",
     "AccessKey": "#{ZephyrAccessKey}#"
     ```
  
  3. **Automatic Resolution**: ConfigurationManager resolves tokens from:
     - User Secrets (local)
     - Environment Variables (CI/CD)
  
  4. **Usage in Code**:
     ```csharp
     var config = ConfigurationManager.Instance;
     var envUrl = config.GetEnvironmentUrl();
     var zephyrConfig = config.GetZephyrConfig();
     ```

## Project Structure

```
PlaywrightFramework/
├── PlaywrightFramework.Core/              # Core Framework Library
│   ├── Configuration/
│   │   └── ConfigurationManager.cs        # Config + Secrets loader
│   ├── Helpers/
│   │   ├── PlaywrightHelper.cs           # Custom Playwright wrapper
│   │   └── MockHandler.cs                # Request/Response mocking
│   ├── Integrations/
│   │   └── ZephyrScaleHelper.cs          # Zephyr integration
│   ├── Logging/
│   │   └── Logger.cs                     # Serilog wrapper
│   ├── Reporting/
│   │   └── ExtentReportHelper.cs         # Extent Reports
│   └── appsettings.json                  # Application settings
│
├── PlaywrightFramework.Tests/             # Test Project
│   ├── Attributes/
│   │   └── ZephyrTestCaseAttribute.cs    # Custom test attribute
│   ├── Base/
│   │   └── BaseTest.cs                   # Base test class
│   ├── Tests/
│   │   └── SampleTests.cs                # Example tests
│   └── .runsettings                      # Parallel config
│
├── .sauce/
│   └── config.yml                        # SauceLabs config
│
├── .github/
│   └── workflows/
│       └── playwright-tests.yml          # CI/CD workflow
│
├── setup.sh / setup.ps1                  # Setup scripts
├── README.md                             # Full documentation
├── QUICKSTART.md                         # Quick start guide
└── PlaywrightFramework.sln              # Solution file
```

## Configuration Flow

```
┌─────────────────────────────────────────────┐
│         Development Environment            │
│                                             │
│  1. Developer runs:                         │
│     dotnet user-secrets set "Key" "Value"   │
│                                             │
│  2. Secrets stored in:                      │
│     ~/.microsoft/usersecrets/{id}/          │
│                                             │
└─────────────────────┬───────────────────────┘
                      │
                      ▼
┌─────────────────────────────────────────────┐
│      ConfigurationManager.Instance          │
│                                             │
│  - Loads appsettings.json                   │
│  - Loads User Secrets (local)               │
│  - Loads Environment Variables (CI/CD)      │
│  - Resolves tokens: #{Token}#               │
│                                             │
└─────────────────────┬───────────────────────┘
                      │
                      ▼
┌─────────────────────────────────────────────┐
│           Test Execution                    │
│                                             │
│  - Environment-specific URLs                │
│  - Zephyr credentials                       │
│  - SauceLabs configuration                  │
│  - Test settings (browser, parallel, etc)   │
│                                             │
└─────────────────────────────────────────────┘
```

## Test Execution Flow

```
Test Start
    │
    ├─→ [OneTimeSetup] Initialize Extent Report
    │
    ├─→ [Setup] Per Test
    │   ├─ Create test in Extent Report
    │   ├─ Initialize Playwright & Browser
    │   ├─ Create PlaywrightHelper
    │   ├─ Create MockHandler
    │   └─ Initialize ZephyrHelper (if test case key present)
    │
    ├─→ [Test Execution]
    │   ├─ Use PlaywrightHelper methods (with auto-logging)
    │   ├─ Use MockHandler for API mocking (optional)
    │   ├─ Log steps to Extent Report
    │   └─ Take screenshots at key points
    │
    ├─→ [TearDown] Per Test
    │   ├─ Screenshot on failure
    │   ├─ Update Extent Report (Pass/Fail/Skip)
    │   ├─ Update Zephyr test execution
    │   ├─ Upload artifacts to Zephyr
    │   └─ Close browser
    │
    └─→ [OneTimeTearDown] Flush Extent Report
```

## Key Design Decisions

### 1. **Configuration Pattern**
- **Centralized**: Single ConfigurationManager for all settings
- **Secure**: Secrets never in source control
- **Flexible**: Token-based replacement for any environment
- **CI/CD Ready**: Environment variables override for pipelines

### 2. **Logging Strategy**
- **Dual Logging**: Console + File (Serilog)
- **Structured**: Separate log methods for different actions
- **Context-Rich**: Test name, timestamp, action details
- **Searchable**: Log files with timestamps for debugging

### 3. **Reporting Architecture**
- **Thread-Safe**: Extent reports support parallel execution
- **Rich Content**: Screenshots, logs, categorization
- **Flexible**: Can extend with custom reporters
- **Professional**: Dark theme, clean UI

### 4. **Test Isolation**
- **Per-Test Browser**: Each test gets fresh browser context
- **Independent State**: No shared state between tests
- **Parallel Safe**: All resources are thread-safe
- **Clean Teardown**: Automatic cleanup after each test

### 5. **Mocking Approach**
- **Playwright Native**: Uses Playwright's routing API
- **Flexible**: Supports multiple mock scenarios
- **Observable**: Request/response logging
- **Controllable**: Add delays, modify headers, block requests

## Usage Examples

### Basic Test
```csharp
[Test]
[Category("Smoke")]
[ZephyrTestCase("TEST-001")]
public async Task Test_Login()
{
    ExtentReportHelper.LogInfo("Testing login functionality");
    
    await PlaywrightHelper.NavigateAsync(Config.GetEnvironmentUrl());
    await PlaywrightHelper.FillAsync("#username", "testuser");
    await PlaywrightHelper.FillAsync("#password", "password");
    await PlaywrightHelper.ClickAsync("#login-btn");
    
    var welcomeMsg = await PlaywrightHelper.GetTextAsync(".welcome");
    Assert.That(welcomeMsg, Does.Contain("Welcome"));
    
    ExtentReportHelper.LogPass("Login successful");
}
```

### Test with Mocking
```csharp
[Test]
public async Task Test_WithMockAPI()
{
    var mockData = new { users = new[] { "Alice", "Bob" } };
    await MockHandler.AddMockRoute("**/api/users", mockData);
    
    await PlaywrightHelper.NavigateAsync("/dashboard");
    await PlaywrightHelper.WaitForSelectorAsync(".user-list");
    
    var users = await PlaywrightHelper.GetElementsAsync(".user-item");
    Assert.That(users.Count, Is.EqualTo(2));
}
```

## Setup Process

1. **Initial Setup**:
   ```bash
   ./setup.sh  # or setup.ps1 on Windows
   ```

2. **Configure Secrets**:
   ```bash
   cd PlaywrightFramework.Tests
   dotnet user-secrets set "EnvironmentName" "DEV"
   dotnet user-secrets set "ZephyrAccessKey" "your-key"
   ```

3. **Run Tests**:
   ```bash
   dotnet test --settings .runsettings
   ```

## CI/CD Integration

### GitHub Actions
- Workflow: `.github/workflows/playwright-tests.yml`
- Multi-browser matrix
- Artifact upload
- PR comments with results

### Environment Variables (CI/CD)
```yaml
env:
  EnvironmentName: QA
  ZephyrAccessKey: ${{ secrets.ZEPHYR_KEY }}
  ZephyrSecretKey: ${{ secrets.ZEPHYR_SECRET }}
  SauceLabsUsername: ${{ secrets.SAUCE_USER }}
```

## Extension Points

1. **Custom Page Objects**: Extend framework with POM pattern
2. **Additional Integrations**: Add TestRail, JIRA, etc.
3. **Custom Reporters**: Implement additional reporting formats
4. **Data Providers**: Add data-driven testing support
5. **API Testing**: Extend with RestSharp for API tests

## Best Practices Implemented

✅ Clean Architecture (Core + Tests separation)  
✅ SOLID Principles  
✅ Singleton Pattern for shared resources  
✅ Factory Pattern for browser initialization  
✅ Dependency Injection ready  
✅ Comprehensive error handling  
✅ Thread-safe parallel execution  
✅ Secure secrets management  
✅ Extensive logging  
✅ Professional reporting  

## Support & Maintenance

- **Documentation**: README.md, QUICKSTART.md
- **Examples**: Sample tests demonstrating all features
- **Scripts**: Automated setup scripts for all platforms
- **CI/CD**: Ready-to-use GitHub Actions workflow
- **Logging**: Detailed logs for troubleshooting

---

This framework is production-ready and follows enterprise-level standards for maintainability, scalability, and security.
