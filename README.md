# Playwright .NET Enterprise Test Automation Framework

A comprehensive enterprise-level UI automation framework built with Playwright .NET, featuring Zephyr Scale integration, Extent Reports, parallel execution, request/response mocking, and SauceLabs support.

## Features

✅ **SOLID Principles** - Built on SOLID principles for maximum extensibility  
✅ **Interface-Based Design** - All services implement interfaces for easy substitution  
✅ **Dependency Injection** - Microsoft.Extensions.DependencyInjection for clean service management  
✅ **BaseTest in Core** - Framework base class in Core project, accessible to all test projects  
✅ **Separate Core and Test Projects** - Clean separation of framework logic and test implementation  
✅ **Zephyr Scale Integration** - Automatic test execution status updates  
✅ **Extent Reports** - Rich HTML reporting with screenshots and logs  
✅ **Custom Playwright Methods** - Enhanced Playwright wrapper with built-in logging  
✅ **SauceLabs Support** - Execute tests on SauceLabs cloud via YAML configuration  
✅ **Parallel Execution** - Run tests in parallel for faster execution  
✅ **Request/Response Mocking** - Mock API calls and intercept network traffic  
✅ **Configuration Management** - Environment-based configuration with secrets support  
✅ **Comprehensive Logging** - Structured logging with Serilog  

## Project Structure

```
PlaywrightFramework/
├── PlaywrightFramework.Core/          # Core framework library
│   ├── Attributes/
│   │   └── ZephyrTestCaseAttribute.cs # Custom Zephyr attribute
│   ├── Base/
│   │   └── BaseTest.cs               # Base test class (NUnit)
│   ├── Configuration/
│   │   └── ConfigurationManager.cs   # Configuration and secrets management
│   ├── Helpers/
│   │   ├── PlaywrightHelper.cs      # Custom Playwright wrapper with logging
│   │   └── MockHandler.cs           # Request/response mocking
│   ├── Infrastructure/
│   │   ├── ServiceContainer.cs      # Dependency Injection container
│   │   └── TestContext.cs           # Thread-local test context
│   ├── Integrations/
│   │   └── ZephyrScaleHelper.cs     # Zephyr Scale integration
│   ├── Logging/
│   │   └── Logger.cs                # Custom logger
│   ├── Reporting/
│   │   └── ExtentReportHelper.cs    # Extent Reports helper
│   └── appsettings.json             # Application settings
│
├── PlaywrightFramework.Tests/        # Test project
│   └── Tests/
│       └── SampleTests.cs            # Example test cases
│
├── .sauce/
│   └── config.yml                   # SauceLabs configuration
│
├── .github/
│   └── workflows/
│       └── playwright-tests.yml     # CI/CD workflow
│
├── setup.sh / setup.ps1             # Setup scripts
├── README.md                        # Full documentation
├── QUICKSTART.md                    # Quick start guide
├── DI_CONTAINER_GUIDE.md            # DI container documentation
├── SOLID_PRINCIPLES.md              # SOLID principles implementation
├── EXTENSION_GUIDE.md               # Guide for adding new features
└── PlaywrightFramework.sln         # Solution file
```

## Setup Instructions

### 1. Prerequisites

- .NET 8.0 SDK or later
- Visual Studio 2022 or VS Code
- Playwright browsers (auto-installed)

### 2. Clone and Restore

```bash
git clone <repository-url>
cd PlaywrightFramework
dotnet restore
```

### 3. Install Playwright Browsers

```bash
cd PlaywrightFramework.Tests
pwsh bin/Debug/net8.0/playwright.ps1 install
```

### 4. Configure Secrets (Local Development)

For local development, configure your secrets using .NET User Secrets:

```bash
cd PlaywrightFramework.Tests

# Initialize user secrets (if not already done)
dotnet user-secrets init

# Set your secrets
dotnet user-secrets set "EnvironmentName" "DEV"
dotnet user-secrets set "ZephyrBaseUrl" "https://api.zephyrscale.smartbear.com/v2"
dotnet user-secrets set "ZephyrAccessKey" "your-access-key"
dotnet user-secrets set "ZephyrSecretKey" "your-secret-key"
dotnet user-secrets set "ZephyrProjectKey" "YOUR-PROJECT"
dotnet user-secrets set "SauceLabsUsername" "your-username"
dotnet user-secrets set "SauceLabsAccessKey" "your-access-key"

# List all secrets
dotnet user-secrets list
```

**Alternative:** Copy `secrets.json.template` to your local machine and populate it, then set the values using the commands above.

### 5. Update appsettings.json

The `appsettings.json` file uses token replacement syntax `#{VariableName}#`. These tokens are automatically replaced by values from:
1. User Secrets (for local development)
2. Environment Variables (for CI/CD pipelines)

No manual changes needed for local development if you've configured User Secrets correctly.

## Running Tests

### Local Execution

```bash
# Run all tests
dotnet test

# Run tests with parallel execution
dotnet test --settings .runsettings

# Run specific test category
dotnet test --filter TestCategory=Smoke

# Run with verbosity
dotnet test --logger "console;verbosity=detailed"
```

### SauceLabs Execution

```bash
# Install saucectl
npm install -g saucectl

# Configure SauceLabs credentials
export SAUCE_USERNAME="your-username"
export SAUCE_ACCESS_KEY="your-access-key"

# Run tests on SauceLabs
saucectl run
```

## Configuration

### Environment Configuration

The framework supports multiple environments (DEV, QA, STAGING, PROD). Set the environment using:

**Local Development:**
```bash
dotnet user-secrets set "EnvironmentName" "QA"
```

**CI/CD Pipeline:**
```bash
export EnvironmentName=QA
# or
$env:EnvironmentName = "QA"  # PowerShell
```

### Parallel Execution Settings

Edit `.runsettings` file:

```xml
<NUnit>
  <NumberOfTestWorkers>4</NumberOfTestWorkers>  <!-- Adjust based on your machine -->
</NUnit>
```

### Browser Configuration

Edit `appsettings.json`:

```json
"TestSettings": {
  "Browser": "chromium",  // chromium, firefox, webkit
  "Headless": false,      // true for headless mode
  "ParallelWorkers": 4
}
```

## Writing Tests

### Basic Test Structure

```csharp
using NUnit.Framework;
using PlaywrightFramework.Core.Attributes;
using PlaywrightFramework.Core.Base;
using PlaywrightFramework.Core.Reporting;

[TestFixture]
public class MyTests : BaseTest
{
    [Test]
    [Category("Smoke")]
    [ZephyrTestCase("TEST-001")]  // Optional: Link to Zephyr test case
    public async Task Test_Example()
    {
        ExtentReportHelper.LogInfo("Test started");
        
        // Navigate
        await PlaywrightHelper!.NavigateAsync("https://example.com");
        
        // Interact with elements
        await PlaywrightHelper.ClickAsync("#button", "Click button");
        await PlaywrightHelper.FillAsync("#input", "text", "Fill input");
        
        // Assertions
        var isVisible = await PlaywrightHelper.IsVisibleAsync("#result");
        Assert.That(isVisible, Is.True);
        
        ExtentReportHelper.LogPass("Test passed successfully");
    }
}
```

### Accessing Services from DI Container

```csharp
[Test]
public async Task Test_WithDependencyInjection()
{
    // Access any registered service from the container
    var logger = GetService<Logger>();
    var config = GetService<ConfigurationManager>();
    
    logger.Info("Accessing services from DI container");
    
    var testSettings = config.GetTestSettings();
    ExtentReportHelper.LogInfo($"Environment: {testSettings.Environment}");
    ExtentReportHelper.LogInfo($"Browser: {testSettings.Browser}");
    
    // Continue with test logic
    await PlaywrightHelper!.NavigateAsync(Config.GetEnvironmentUrl());
}
```

**Note:** All framework services are managed via Dependency Injection. See `DI_CONTAINER_GUIDE.md` for detailed information.

### Using Request/Response Mocking

```csharp
[Test]
public async Task Test_WithMocking()
{
    // Mock API response
    var mockData = new { status = "success", data = "mocked" };
    await MockHandler!.AddMockRoute("**/api/data", mockData, 200, "GET");
    
    // Block specific requests
    await MockHandler.BlockRequest("**/analytics/**");
    
    // Add delay to simulate slow network
    await MockHandler.AddDelayToRoute("**/api/slow", 2000);
    
    // Your test logic here
    await PlaywrightHelper!.NavigateAsync("https://example.com");
    
    // Wait for specific API response
    var response = await MockHandler.WaitForResponse("**/api/data");
    Assert.That(response.Status, Is.EqualTo(200));
}
```

### Capturing Screenshots

```csharp
// Automatic on failure (handled by BaseTest)

// Manual screenshot
var screenshotPath = await CaptureScreenshot("step-name");
ExtentReportHelper.AttachScreenshot(screenshotPath, "Description");
```

## Zephyr Scale Integration

### Setup

1. Get your Zephyr Scale API credentials
2. Set them in user secrets or environment variables
3. Add `[ZephyrTestCase("TEST-XXX")]` attribute to your tests

### Example

```csharp
[Test]
[ZephyrTestCase("TEST-001")]
public async Task Test_WithZephyrIntegration()
{
    // Your test code
    // Test execution status will be automatically updated in Zephyr
}
```

The framework automatically updates test execution status in Zephyr Scale:
- ✅ Pass → "Pass"
- ❌ Fail → "Fail" (with error details and screenshots)
- ⏭️ Skip → "Not Executed"

## Reports

### Extent Reports

After test execution, find the HTML report in:
```
reports/extent-report-{timestamp}.html
```

Open in a browser to view:
- Test execution summary
- Detailed test steps
- Screenshots
- Pass/Fail statistics
- Execution timeline

### Logs

Detailed logs are saved in:
```
logs/test-execution-{timestamp}.log
```

### Screenshots

Screenshots are saved in:
```
screenshots/{test-name}_{description}_{timestamp}.png
```

### Videos (if enabled)

Test execution videos are saved in:
```
videos/{test-name}.webm
```

## CI/CD Integration

### GitHub Actions Example

```yaml
name: Playwright Tests

on: [push, pull_request]

jobs:
  test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3
      
      - name: Setup .NET
        uses: actions/setup-dotnet@v3
        with:
          dotnet-version: '8.0.x'
      
      - name: Restore dependencies
        run: dotnet restore
      
      - name: Install Playwright browsers
        run: pwsh PlaywrightFramework.Tests/bin/Debug/net8.0/playwright.ps1 install
      
      - name: Run tests
        env:
          EnvironmentName: QA
          ZephyrAccessKey: ${{ secrets.ZEPHYR_ACCESS_KEY }}
          ZephyrSecretKey: ${{ secrets.ZEPHYR_SECRET_KEY }}
        run: dotnet test --settings .runsettings
      
      - name: Upload test results
        uses: actions/upload-artifact@v3
        if: always()
        with:
          name: test-results
          path: |
            reports/
            screenshots/
            logs/
```

### Azure DevOps Example

```yaml
trigger:
  - main

pool:
  vmImage: 'ubuntu-latest'

variables:
  - group: PlaywrightSecrets  # Variable group with secrets

steps:
  - task: UseDotNet@2
    inputs:
      version: '8.0.x'
  
  - script: dotnet restore
    displayName: 'Restore packages'
  
  - script: pwsh PlaywrightFramework.Tests/bin/Debug/net8.0/playwright.ps1 install
    displayName: 'Install Playwright browsers'
  
  - script: dotnet test --settings .runsettings --logger trx
    displayName: 'Run tests'
    env:
      EnvironmentName: $(EnvironmentName)
      ZephyrAccessKey: $(ZephyrAccessKey)
      ZephyrSecretKey: $(ZephyrSecretKey)
  
  - task: PublishTestResults@2
    inputs:
      testResultsFormat: 'VSTest'
      testResultsFiles: '**/*.trx'
```

## Troubleshooting

### Playwright browsers not found
```bash
pwsh bin/Debug/net8.0/playwright.ps1 install
```

### Secrets not loading
```bash
# Verify secrets are set
dotnet user-secrets list

# Ensure UserSecretsId is in .csproj
```

### Tests not running in parallel
Check `.runsettings` configuration and ensure `[Parallelizable(ParallelScope.All)]` attribute is present.

### Zephyr integration failing
- Verify API credentials are correct
- Check network connectivity to Zephyr Scale
- Review logs for detailed error messages

## Best Practices

1. **Use Page Object Model** - Create page classes for better maintainability
2. **Descriptive Test Names** - Use clear, descriptive test method names
3. **Proper Logging** - Log all important steps
4. **Screenshots** - Capture screenshots at critical points
5. **Assertions** - Use meaningful assertion messages
6. **Clean Up** - BaseTest handles cleanup automatically
7. **Categories** - Use test categories for better organization
8. **Secrets Security** - Never commit secrets to version control

## Support

For issues and questions:
- Check the logs in `logs/` directory
- Review Extent Reports for detailed test execution information
- Consult Playwright documentation: https://playwright.dev/dotnet/

## License

[Your License Here]
