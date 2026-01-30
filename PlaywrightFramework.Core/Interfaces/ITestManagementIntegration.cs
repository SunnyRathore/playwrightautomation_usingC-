namespace PlaywrightFramework.Core.Interfaces
{
    /// <summary>
    /// Interface for test management tool integration (Zephyr, TestRail, etc.)
    /// Allows multiple test management implementations
    /// </summary>
    public interface ITestManagementIntegration
    {
        Task<string> CreateTestCycle(string cycleName, string? description = null);
        Task<bool> UpdateTestExecution(string testCaseKey, string status, string? comment = null, 
            List<string>? attachments = null);
        Task<bool> UpdateTestExecutionInCycle(string cycleKey, string testCaseKey, 
            string status, string? comment = null);
    }
}
