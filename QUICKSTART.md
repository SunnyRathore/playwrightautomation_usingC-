# Quick Start Guide

## 5-Minute Setup

### Prerequisites
- .NET 8.0 SDK
- PowerShell (for Windows) or Bash (for Linux/Mac)

### Setup Steps

#### Windows
```powershell
# 1. Clone the repository
git clone <repository-url>
cd PlaywrightFramework

# 2. Run setup script
.\setup.ps1

# 3. Run your first test
dotnet test
```

#### Linux/Mac
```bash
# 1. Clone the repository
git clone <repository-url>
cd PlaywrightFramework

# 2. Make setup script executable
chmod +x setup.sh

# 3. Run setup script
./setup.sh

# 4. Run your first test
dotnet test
```

## Manual Setup (if scripts fail)

```bash
# 1. Restore packages
dotnet restore

# 2. Build
dotnet build

# 3. Install Playwright browsers
cd PlaywrightFramework.Tests/bin/Debug/net8.0
pwsh playwright.ps1 install
cd ../../../..

# 4. Configure secrets
cd PlaywrightFramework.Tests
dotnet user-secrets init
dotnet user-secrets set "EnvironmentName" "DEV"

# 5. Run tests
dotnet test
```

## Running Tests

### Basic Commands

```bash
# Run all tests
dotnet test

# Run with parallel execution (4 workers)
dotnet test --settings .runsettings

# Run specific category
dotnet test --filter TestCategory=Smoke

# Run specific test
dotnet test --filter "FullyQualifiedName~Test_NavigationAndSearch"

# Run with verbose output
dotnet test --logger "console;verbosity=detailed"
```

### Viewing Results

After test execution:
- **HTML Report**: `reports/extent-report-*.html` (open in browser)
- **Logs**: `logs/test-execution-*.log`
- **Screenshots**: `screenshots/` folder
- **Videos**: `videos/` folder (if enabled)

## Writing Your First Test

Create a new test file: `PlaywrightFramework.Tests/Tests/MyFirstTest.cs`

```csharp
using NUnit.Framework;
using PlaywrightFramework.Core.Reporting;
using PlaywrightFramework.Tests.Base;

namespace PlaywrightFramework.Tests.Tests
{
    [TestFixture]
    public class MyFirstTest : BaseTest
    {
        [Test]
        [Category("Smoke")]
        public async Task Test_MyFirstTest()
        {
            ExtentReportHelper.LogInfo("Starting my first test");
            
            // Navigate to a website
            await PlaywrightHelper!.NavigateAsync("https://playwright.dev");
            
            // Click on "Get Started" button
            await PlaywrightHelper.ClickAsync("text=Get started");
            
            // Verify we're on the docs page
            var url = Page!.Url;
            Assert.That(url, Does.Contain("/docs/intro"));
            
            ExtentReportHelper.LogPass("Test completed successfully!");
        }
    }
}
```

Run it:
```bash
dotnet test --filter "FullyQualifiedName~MyFirstTest"
```

## Configuration

### Setting Environment

```bash
# Via secrets (recommended for local)
dotnet user-secrets set "EnvironmentName" "QA"

# Via environment variable
export EnvironmentName=QA  # Linux/Mac
$env:EnvironmentName = "QA"  # PowerShell
set EnvironmentName=QA  # Windows CMD
```

### Browser Selection

Edit `appsettings.json`:
```json
"TestSettings": {
  "Browser": "chromium",  // or "firefox" or "webkit"
  "Headless": false       // true to hide browser
}
```

### Parallel Execution

Edit `.runsettings`:
```xml
<NumberOfTestWorkers>4</NumberOfTestWorkers>
```

Or command line:
```bash
dotnet test -- NUnit.NumberOfTestWorkers=8
```

## Common Issues

### Issue: "Playwright browsers not found"
**Solution:**
```bash
cd PlaywrightFramework.Tests/bin/Debug/net8.0
pwsh playwright.ps1 install
```

### Issue: "Configuration not loading"
**Solution:**
```bash
# Check secrets
cd PlaywrightFramework.Tests
dotnet user-secrets list

# Re-initialize if needed
dotnet user-secrets clear
dotnet user-secrets set "EnvironmentName" "DEV"
```

### Issue: "Tests running sequentially"
**Solution:**
- Ensure `[Parallelizable(ParallelScope.All)]` is on your test class
- Use `.runsettings` file: `dotnet test --settings .runsettings`

## Next Steps

1. ✅ Run the sample tests to verify setup
2. 📖 Read the full README.md for detailed documentation
3. 🔧 Configure Zephyr Scale integration (optional)
4. 🌐 Setup SauceLabs for cloud execution (optional)
5. 🎨 Customize the framework for your needs

## Quick Reference

| Task | Command |
|------|---------|
| Run all tests | `dotnet test` |
| Run parallel | `dotnet test --settings .runsettings` |
| Run category | `dotnet test --filter TestCategory=Smoke` |
| View secrets | `dotnet user-secrets list` |
| Set secret | `dotnet user-secrets set "Key" "Value"` |
| Build | `dotnet build` |
| Clean | `dotnet clean` |

## Getting Help

- 📖 Check README.md for detailed documentation
- 🔍 Review logs in `logs/` directory
- 📊 Check Extent Reports in `reports/` directory
- 🐛 Look for error screenshots in `screenshots/` directory

Happy Testing! 🚀
