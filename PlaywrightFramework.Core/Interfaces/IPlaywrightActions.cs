using Microsoft.Playwright;

namespace PlaywrightFramework.Core.Interfaces
{
    /// <summary>
    /// Interface for Playwright browser automation operations
    /// Follows Interface Segregation - focused on page interactions
    /// Open/Closed Principle - open for extension (new methods), closed for modification
    /// </summary>
    public interface IPlaywrightActions
    {
        Task<IPage> NavigateAsync(string url);
        Task ClickAsync(string selector, string description = "");
        Task FillAsync(string selector, string value, string description = "");
        Task<string> GetTextAsync(string selector, string description = "");
        Task<bool> IsVisibleAsync(string selector, string description = "");
        Task WaitForSelectorAsync(string selector, int timeout = 30000, string description = "");
        Task<IElementHandle> GetElementAsync(string selector);
        Task<IReadOnlyList<IElementHandle>> GetElementsAsync(string selector);
        Task SelectOptionAsync(string selector, string value, string description = "");
        Task PressKeyAsync(string key, string description = "");
        Task<string> TakeScreenshotAsync(string screenshotName);
        Task<T> EvaluateAsync<T>(string script, object? arg = null);
        Task WaitForTimeoutAsync(int milliseconds);
        Task WaitForLoadStateAsync(LoadState state = LoadState.Load);
        Task<string> GetAttributeAsync(string selector, string attributeName);
    }
}
