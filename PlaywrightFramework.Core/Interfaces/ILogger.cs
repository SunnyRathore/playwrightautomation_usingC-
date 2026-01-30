namespace PlaywrightFramework.Core.Interfaces
{
    /// <summary>
    /// Interface for logging operations
    /// Follows Interface Segregation Principle - focused only on logging
    /// </summary>
    public interface ILogger
    {
        void Info(string message, params object[] args);
        void Debug(string message, params object[] args);
        void Warning(string message, params object[] args);
        void Error(string message, params object[] args);
        void Error(Exception ex, string message, params object[] args);
        void Fatal(string message, params object[] args);
        void Fatal(Exception ex, string message, params object[] args);
        void StepInfo(string stepName, string description = "");
        void TestStart(string testName);
        void TestEnd(string testName, string status);
        void ApiRequest(string method, string url, string? body = null);
        void ApiResponse(int statusCode, string? body = null);
    }
}
