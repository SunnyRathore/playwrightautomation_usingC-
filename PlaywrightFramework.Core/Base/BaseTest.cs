using Microsoft.Playwright;
using NUnit.Framework;
using PlaywrightFramework.Core.Configuration;
using PlaywrightFramework.Core.Helpers;
using PlaywrightFramework.Core.Infrastructure;
using PlaywrightFramework.Core.Integrations;
using PlaywrightFramework.Core.Interfaces;
using PlaywrightFramework.Core.Logging;
using PlaywrightFramework.Core.Reporting;

namespace PlaywrightFramework.Core.Base
{
    /// <summary>
    /// Base test class following SOLID principles
    /// - Single Responsibility: Manages test lifecycle
    /// - Open/Closed: Open for extension (override methods), closed for modification
    /// - Liskov Substitution: Can be substituted with derived classes
    /// - Interface Segregation: Depends on specific interfaces
    /// - Dependency Inversion: Depends on abstractions (interfaces), not concrete types
    /// </summary>
    [Parallelizable(ParallelScope.All)]
    public abstract class BaseTest
    {
        // Services from DI Container - using interfaces (Dependency Inversion)
        protected ILogger Logger { get; private set; } = null!;
        protected IConfigurationManager Config { get; private set; } = null!;
        protected ITestReporter Reporter { get; private set; } = null!;
        protected ITestManagementIntegration? TestManagement { get; private set; }

        // Test-specific instances from TestContext
        protected IPlaywright? Playwright => TestContext.Current.Playwright;
        protected IBrowser? Browser => TestContext.Current.Browser;
        protected IBrowserContext? Context => TestContext.Current.Context;
        protected IPage? Page => TestContext.Current.Page;
        protected IPlaywrightActions? PlaywrightHelper => TestContext.Current.PlaywrightHelper;
        protected IRequestMocker? MockHandler => TestContext.Current.MockHandler;

        [OneTimeSetUp]
        public virtual void OneTimeSetup()
        {
            // Initialize services from container using interfaces
            Logger = ServiceContainer.Instance.GetRequiredService<ILogger>();
            Config = ServiceContainer.Instance.GetRequiredService<IConfigurationManager>();
            Reporter = ServiceContainer.Instance.GetRequiredService<ITestReporter>();

            Reporter.InitializeReport();
            Logger.Info("Test suite initialization started");
        }

        [SetUp]
        public async Task Setup()
        {
            // Reset test context for new test
            TestContext.Current.Reset();

            TestContext.Current.CurrentTestName = TestContext.CurrentContext.Test.Name;
            Logger.TestStart(TestContext.Current.CurrentTestName);

            // Create test in Report
            Reporter.CreateTest(
                TestContext.Current.CurrentTestName,
                TestContext.CurrentContext.Test.FullName);

            // Get test management test case key from test attribute if present
            TestContext.Current.ZephyrTestCaseKey = GetZephyrTestCaseKey();

            try
            {
                await InitializePlaywright();
                await InitializeHelpers();

                Logger.Info("Test setup completed successfully");
                Reporter.LogInfo("Browser and page initialized successfully");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error during test setup");
                Reporter.LogFail(ex);
                throw;
            }
        }

        protected virtual async Task InitializePlaywright()
        {
            // Initialize Playwright
            TestContext.Current.Playwright = await Microsoft.Playwright.Playwright.CreateAsync();

            var testSettings = Config.GetTestSettings();

            // Launch browser
            var browserType = testSettings.Browser.ToLower() switch
            {
                "firefox" => TestContext.Current.Playwright.Firefox,
                "webkit" => TestContext.Current.Playwright.Webkit,
                _ => TestContext.Current.Playwright.Chromium
            };

            var launchOptions = new BrowserTypeLaunchOptions
            {
                Headless = testSettings.Headless,
                SlowMo = testSettings.SlowMo
            };

            // Check if running on SauceLabs
            if (IsSauceLabsExecution())
            {
                var sauceConfig = Config.GetSauceLabsConfig();
                launchOptions.Args = new[]
                {
                    "--remote-debugging-port=9222",
                    $"--user-data-dir=/tmp/playwright-{Guid.NewGuid()}"
                };
            }

            TestContext.Current.Browser = await browserType.LaunchAsync(launchOptions);

            // Create context with video recording if enabled
            var contextOptions = new BrowserNewContextOptions
            {
                ViewportSize = new ViewportSize { Width = 1920, Height = 1080 },
                RecordVideoDir = testSettings.VideoEnabled ? "videos/" : null,
                RecordVideoSize = testSettings.VideoEnabled
                    ? new RecordVideoSize { Width = 1920, Height = 1080 }
                    : null
            };

            TestContext.Current.Context = await TestContext.Current.Browser.NewContextAsync(contextOptions);
            TestContext.Current.Page = await TestContext.Current.Context.NewPageAsync();
        }

        protected virtual async Task InitializeHelpers()
        {
            // Initialize helpers with current page
            if (TestContext.Current.Page != null)
            {
                TestContext.Current.PlaywrightHelper = new PlaywrightHelper(TestContext.Current.Page);
                TestContext.Current.MockHandler = new MockHandler(TestContext.Current.Page);
            }

            // Initialize Test Management helper if test case key is present
            if (!string.IsNullOrEmpty(TestContext.Current.ZephyrTestCaseKey))
            {
                TestManagement = ServiceContainer.Instance.GetService<ITestManagementIntegration>();
            }

            await Task.CompletedTask;
        }

        [TearDown]
        public async Task TearDown()
        {
            var testStatus = TestContext.CurrentContext.Result.Outcome.Status;
            var testStatusString = testStatus.ToString();

            Logger.TestEnd(TestContext.Current.CurrentTestName ?? "Unknown", testStatusString);

            try
            {
                // Take screenshot on failure
                if (testStatus == NUnit.Framework.Interfaces.TestStatus.Failed && Page != null)
                {
                    var screenshotPath = await CaptureScreenshot("failure");
                    TestContext.Current.Screenshots.Add(screenshotPath);
                    Reporter.AttachScreenshot(screenshotPath, "Failure Screenshot");
                }

                // Update test status in Report
                var errorMessage = TestContext.CurrentContext.Result.Message;
                var stackTrace = TestContext.CurrentContext.Result.StackTrace;

                switch (testStatus)
                {
                    case NUnit.Framework.Interfaces.TestStatus.Passed:
                        Reporter.LogPass($"Test passed: {TestContext.Current.CurrentTestName}");
                        break;
                    case NUnit.Framework.Interfaces.TestStatus.Failed:
                        Reporter.LogFail($"Test failed: {errorMessage}", stackTrace);
                        break;
                    case NUnit.Framework.Interfaces.TestStatus.Skipped:
                        Reporter.LogSkip($"Test skipped: {TestContext.Current.CurrentTestName}");
                        break;
                }

                // Update test management execution if test case key is present
                if (!string.IsNullOrEmpty(TestContext.Current.ZephyrTestCaseKey) && TestManagement != null)
                {
                    var testMgmtStatus = MapNUnitStatusToTestManagement(testStatus);
                    var comment = testStatus == NUnit.Framework.Interfaces.TestStatus.Failed
                        ? $"Test failed: {errorMessage}"
                        : $"Test {testStatusString}";

                    await TestManagement.UpdateTestExecution(
                        TestContext.Current.ZephyrTestCaseKey,
                        testMgmtStatus,
                        comment,
                        TestContext.Current.Screenshots);

                    Logger.Info("Test management execution updated for test case: {TestCaseKey}",
                        TestContext.Current.ZephyrTestCaseKey);
                }

                // Get video path if recording was enabled
                if (Page != null && Page.Video != null)
                {
                    var videoPath = await Page.Video.PathAsync();
                    Logger.Info("Video recorded at: {VideoPath}", videoPath);
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error during test teardown");
            }
            finally
            {
                await CleanupResources();
            }
        }

        protected virtual async Task CleanupResources()
        {
            // Close browser and cleanup
            if (TestContext.Current.Context != null)
            {
                await TestContext.Current.Context.CloseAsync();
            }

            if (TestContext.Current.Browser != null)
            {
                await TestContext.Current.Browser.CloseAsync();
            }

            TestContext.Current.Playwright?.Dispose();

            // Reset test context
            TestContext.Current.Reset();
        }

        [OneTimeTearDown]
        public virtual void OneTimeTearDown()
        {
            Reporter.FlushReport();
            Logger.Info("Test suite execution completed");
        }

        protected async Task<string> CaptureScreenshot(string name)
        {
            if (PlaywrightHelper == null)
            {
                throw new InvalidOperationException("PlaywrightHelper is not initialized");
            }

            var screenshotName = $"{TestContext.Current.CurrentTestName}_{name}_{DateTime.Now:yyyyMMddHHmmss}";
            return await PlaywrightHelper.TakeScreenshotAsync(screenshotName);
        }

        private string? GetZephyrTestCaseKey()
        {
            var attributes = TestContext.CurrentContext.Test.Properties["ZephyrTestCaseKey"];
            return attributes.Count > 0 ? attributes[0]?.ToString() : null;
        }

        private bool IsSauceLabsExecution()
        {
            return !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SAUCE_USERNAME")) ||
                   !string.IsNullOrEmpty(Config.GetSauceLabsConfig().Username);
        }

        private string MapNUnitStatusToTestManagement(NUnit.Framework.Interfaces.TestStatus status)
        {
            return status switch
            {
                NUnit.Framework.Interfaces.TestStatus.Passed => TestExecutionStatus.Pass,
                NUnit.Framework.Interfaces.TestStatus.Failed => TestExecutionStatus.Fail,
                NUnit.Framework.Interfaces.TestStatus.Skipped => TestExecutionStatus.NotExecuted,
                _ => TestExecutionStatus.NotExecuted
            };
        }

        /// <summary>
        /// Get a service from the DI container
        /// </summary>
        protected T GetService<T>() where T : notnull
        {
            return ServiceContainer.Instance.GetRequiredService<T>();
        }
    }
}
