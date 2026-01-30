using AventStack.ExtentReports;

namespace PlaywrightFramework.Core.Interfaces
{
    /// <summary>
    /// Interface for test reporting operations
    /// Allows for multiple reporting implementations (Extent, Allure, etc.)
    /// </summary>
    public interface ITestReporter
    {
        void InitializeReport(string reportPath = "");
        ExtentTest CreateTest(string testName, string? description = null);
        ExtentTest? GetCurrentTest();
        void LogPass(string details);
        void LogFail(string details, string? stackTrace = null);
        void LogFail(Exception ex);
        void LogSkip(string details);
        void LogInfo(string details);
        void LogWarning(string details);
        void LogDebug(string details);
        void AttachScreenshot(string screenshotPath, string title = "Screenshot");
        void AssignCategory(string category);
        void AssignAuthor(string author);
        void AssignDevice(string device);
        ExtentTest CreateNode(string nodeName, string? description = null);
        void FlushReport();
        void AddTestRunInfo(string key, string value);
    }
}
