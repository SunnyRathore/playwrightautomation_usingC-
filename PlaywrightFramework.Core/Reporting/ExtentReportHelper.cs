using AventStack.ExtentReports;
using AventStack.ExtentReports.Reporter;
using AventStack.ExtentReports.Reporter.Configuration;
using PlaywrightFramework.Core.Interfaces;
using PlaywrightFramework.Core.Logging;

namespace PlaywrightFramework.Core.Reporting
{
    public class ExtentReportHelper : ITestReporter
    {
        private static ExtentReports? _extent;
        private static ExtentTest? _test;
        private static readonly object _lock = new();
        private static readonly ILogger _logger = Logger.Instance;
        private static readonly Dictionary<string, ExtentTest> _tests = new();
        private static readonly ThreadLocal<ExtentTest> _currentTest = new();

        public void InitializeReport(string reportPath = "")
        {
            lock (_lock)
            {
                if (_extent == null)
                {
                    if (string.IsNullOrEmpty(reportPath))
                    {
                        reportPath = $"reports/extent-report-{DateTime.Now:yyyyMMdd-HHmmss}.html";
                    }

                    Directory.CreateDirectory(Path.GetDirectoryName(reportPath) ?? "reports");

                    var htmlReporter = new ExtentHtmlReporter(reportPath);
                    htmlReporter.Config.Theme = Theme.Dark;
                    htmlReporter.Config.DocumentTitle = "Playwright Automation Test Report";
                    htmlReporter.Config.ReportName = "Test Execution Report";
                    htmlReporter.Config.Encoding = "utf-8";
                    htmlReporter.Config.CSS = @"
                        .test-dashboard .panel {
                            box-shadow: 0 2px 4px rgba(0,0,0,0.1);
                        }
                        .test-detail {
                            font-size: 14px;
                        }
                    ";

                    _extent = new ExtentReports();
                    _extent.AttachReporter(htmlReporter);
                    
                    // Add system information
                    _extent.AddSystemInfo("OS", Environment.OSVersion.ToString());
                    _extent.AddSystemInfo("User", Environment.UserName);
                    _extent.AddSystemInfo("Machine", Environment.MachineName);
                    _extent.AddSystemInfo(".NET Version", Environment.Version.ToString());
                    
                    _logger.Info("Extent Report initialized at: {ReportPath}", reportPath);
                }
            }
        }

        public ExtentTest CreateTest(string testName, string? description = null)
        {
            if (_extent == null)
            {
                InitializeReport();
            }

            lock (_lock)
            {
                var test = _extent!.CreateTest(testName, description ?? string.Empty);
                _tests[testName] = test;
                _currentTest.Value = test;
                _logger.Info("Created test in report: {TestName}", testName);
                return test;
            }
        }

        public ExtentTest? GetCurrentTest()
        {
            return _currentTest.Value;
        }

        public void LogPass(string details)
        {
            _currentTest.Value?.Pass(details);
            _logger.Info("[PASS] {Details}", details);
        }

        public void LogFail(string details, string? stackTrace = null)
        {
            if (!string.IsNullOrEmpty(stackTrace))
            {
                _currentTest.Value?.Fail($"{details}\n\nStack Trace:\n{stackTrace}");
            }
            else
            {
                _currentTest.Value?.Fail(details);
            }
            _logger.Error("[FAIL] {Details}", details);
        }

        public void LogFail(Exception ex)
        {
            _currentTest.Value?.Fail(ex);
            _logger.Error(ex, "[FAIL] Exception occurred");
        }

        public void LogSkip(string details)
        {
            _currentTest.Value?.Skip(details);
            _logger.Warning("[SKIP] {Details}", details);
        }

        public void LogInfo(string details)
        {
            _currentTest.Value?.Info(details);
            _logger.Info("[INFO] {Details}", details);
        }

        public void LogWarning(string details)
        {
            _currentTest.Value?.Warning(details);
            _logger.Warning("[WARNING] {Details}", details);
        }

        public void LogDebug(string details)
        {
            _currentTest.Value?.Debug(details);
            _logger.Debug("[DEBUG] {Details}", details);
        }

        public void AttachScreenshot(string screenshotPath, string title = "Screenshot")
        {
            if (File.Exists(screenshotPath))
            {
                _currentTest.Value?.AddScreenCaptureFromPath(screenshotPath, title);
                _logger.Info("Screenshot attached to report: {ScreenshotPath}", screenshotPath);
            }
            else
            {
                _logger.Warning("Screenshot file not found: {ScreenshotPath}", screenshotPath);
            }
        }

        public void AssignCategory(string category)
        {
            _currentTest.Value?.AssignCategory(category);
        }

        public void AssignAuthor(string author)
        {
            _currentTest.Value?.AssignAuthor(author);
        }

        public void AssignDevice(string device)
        {
            _currentTest.Value?.AssignDevice(device);
        }

        public ExtentTest CreateNode(string nodeName, string? description = null)
        {
            if (_currentTest.Value == null)
            {
                throw new InvalidOperationException("No active test found. Create a test first.");
            }

            var node = _currentTest.Value.CreateNode(nodeName, description ?? string.Empty);
            _logger.Info("Created node in report: {NodeName}", nodeName);
            return node;
        }

        public void FlushReport()
        {
            lock (_lock)
            {
                _extent?.Flush();
                _logger.Info("Extent Report flushed");
            }
        }

        public void AddTestRunInfo(string key, string value)
        {
            lock (_lock)
            {
                _extent?.AddSystemInfo(key, value);
            }
        }
    }
}
