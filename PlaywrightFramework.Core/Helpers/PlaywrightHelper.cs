using Microsoft.Playwright;
using PlaywrightFramework.Core.Interfaces;
using PlaywrightFramework.Core.Logging;

namespace PlaywrightFramework.Core.Helpers
{
    public class PlaywrightHelper : IPlaywrightActions
    {
        private readonly IPage _page;
        private readonly ILogger _logger;

        public PlaywrightHelper(IPage page)
        {
            _page = page;
            _logger = Logger.Instance;
        }

        public async Task<IPage> NavigateAsync(string url)
        {
            _logger.Info("Navigating to URL: {Url}", url);
            try
            {
                await _page.GotoAsync(url, new PageGotoOptions 
                { 
                    WaitUntil = WaitUntilState.NetworkIdle,
                    Timeout = 60000 
                });
                _logger.Info("Successfully navigated to: {Url}", url);
                return _page;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to navigate to URL: {Url}", url);
                throw;
            }
        }

        public async Task ClickAsync(string selector, string description = "")
        {
            var logMessage = string.IsNullOrEmpty(description) 
                ? $"Clicking element: {selector}" 
                : $"Clicking element: {selector} - {description}";
            
            _logger.Info(logMessage);
            try
            {
                await _page.ClickAsync(selector);
                _logger.Info("Successfully clicked: {Selector}", selector);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to click element: {Selector}", selector);
                await TakeScreenshotAsync($"click-failed-{DateTime.Now:yyyyMMddHHmmss}");
                throw;
            }
        }

        public async Task FillAsync(string selector, string value, string description = "")
        {
            var logMessage = string.IsNullOrEmpty(description) 
                ? $"Filling element: {selector}" 
                : $"Filling element: {selector} - {description}";
            
            _logger.Info(logMessage);
            try
            {
                await _page.FillAsync(selector, value);
                _logger.Info("Successfully filled: {Selector} with value", selector);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to fill element: {Selector}", selector);
                await TakeScreenshotAsync($"fill-failed-{DateTime.Now:yyyyMMddHHmmss}");
                throw;
            }
        }

        public async Task<string> GetTextAsync(string selector, string description = "")
        {
            var logMessage = string.IsNullOrEmpty(description) 
                ? $"Getting text from element: {selector}" 
                : $"Getting text from element: {selector} - {description}";
            
            _logger.Info(logMessage);
            try
            {
                var text = await _page.TextContentAsync(selector) ?? string.Empty;
                _logger.Info("Successfully retrieved text from: {Selector}", selector);
                return text;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to get text from element: {Selector}", selector);
                await TakeScreenshotAsync($"gettext-failed-{DateTime.Now:yyyyMMddHHmmss}");
                throw;
            }
        }

        public async Task<bool> IsVisibleAsync(string selector, string description = "")
        {
            var logMessage = string.IsNullOrEmpty(description) 
                ? $"Checking visibility of element: {selector}" 
                : $"Checking visibility of element: {selector} - {description}";
            
            _logger.Info(logMessage);
            try
            {
                var isVisible = await _page.IsVisibleAsync(selector);
                _logger.Info("Element visibility check for {Selector}: {IsVisible}", selector, isVisible);
                return isVisible;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to check visibility of element: {Selector}", selector);
                return false;
            }
        }

        public async Task WaitForSelectorAsync(string selector, int timeout = 30000, string description = "")
        {
            var logMessage = string.IsNullOrEmpty(description) 
                ? $"Waiting for element: {selector}" 
                : $"Waiting for element: {selector} - {description}";
            
            _logger.Info(logMessage);
            try
            {
                await _page.WaitForSelectorAsync(selector, new PageWaitForSelectorOptions 
                { 
                    Timeout = timeout 
                });
                _logger.Info("Element found: {Selector}", selector);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Element not found within timeout: {Selector}", selector);
                await TakeScreenshotAsync($"waitfor-failed-{DateTime.Now:yyyyMMddHHmmss}");
                throw;
            }
        }

        public async Task<IElementHandle> GetElementAsync(string selector)
        {
            _logger.Info("Getting element: {Selector}", selector);
            try
            {
                var element = await _page.QuerySelectorAsync(selector);
                if (element == null)
                {
                    throw new Exception($"Element not found: {selector}");
                }
                _logger.Info("Successfully retrieved element: {Selector}", selector);
                return element;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to get element: {Selector}", selector);
                throw;
            }
        }

        public async Task<IReadOnlyList<IElementHandle>> GetElementsAsync(string selector)
        {
            _logger.Info("Getting elements: {Selector}", selector);
            try
            {
                var elements = await _page.QuerySelectorAllAsync(selector);
                _logger.Info("Found {Count} elements for: {Selector}", elements.Count, selector);
                return elements;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to get elements: {Selector}", selector);
                throw;
            }
        }

        public async Task SelectOptionAsync(string selector, string value, string description = "")
        {
            var logMessage = string.IsNullOrEmpty(description) 
                ? $"Selecting option in: {selector}" 
                : $"Selecting option in: {selector} - {description}";
            
            _logger.Info(logMessage);
            try
            {
                await _page.SelectOptionAsync(selector, value);
                _logger.Info("Successfully selected option: {Value} in {Selector}", value, selector);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to select option in: {Selector}", selector);
                await TakeScreenshotAsync($"select-failed-{DateTime.Now:yyyyMMddHHmmss}");
                throw;
            }
        }

        public async Task PressKeyAsync(string key, string description = "")
        {
            var logMessage = string.IsNullOrEmpty(description) 
                ? $"Pressing key: {key}" 
                : $"Pressing key: {key} - {description}";
            
            _logger.Info(logMessage);
            try
            {
                await _page.Keyboard.PressAsync(key);
                _logger.Info("Successfully pressed key: {Key}", key);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to press key: {Key}", key);
                throw;
            }
        }

        public async Task<string> TakeScreenshotAsync(string screenshotName)
        {
            _logger.Info("Taking screenshot: {ScreenshotName}", screenshotName);
            try
            {
                var screenshotPath = $"screenshots/{screenshotName}.png";
                Directory.CreateDirectory("screenshots");
                
                await _page.ScreenshotAsync(new PageScreenshotOptions 
                { 
                    Path = screenshotPath,
                    FullPage = true 
                });
                
                _logger.Info("Screenshot saved: {ScreenshotPath}", screenshotPath);
                return screenshotPath;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to take screenshot: {ScreenshotName}", screenshotName);
                throw;
            }
        }

        public async Task<T> EvaluateAsync<T>(string script, object? arg = null)
        {
            _logger.Info("Executing JavaScript: {Script}", script);
            try
            {
                var result = await _page.EvaluateAsync<T>(script, arg);
                _logger.Info("JavaScript executed successfully");
                return result;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to execute JavaScript: {Script}", script);
                throw;
            }
        }

        public async Task WaitForTimeoutAsync(int milliseconds)
        {
            _logger.Info("Waiting for {Milliseconds}ms", milliseconds);
            await _page.WaitForTimeoutAsync(milliseconds);
        }

        public async Task WaitForLoadStateAsync(LoadState state = LoadState.Load)
        {
            _logger.Info("Waiting for load state: {State}", state);
            try
            {
                await _page.WaitForLoadStateAsync(state);
                _logger.Info("Load state reached: {State}", state);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to reach load state: {State}", state);
                throw;
            }
        }

        public async Task<string> GetAttributeAsync(string selector, string attributeName)
        {
            _logger.Info("Getting attribute {AttributeName} from element: {Selector}", attributeName, selector);
            try
            {
                var attribute = await _page.GetAttributeAsync(selector, attributeName) ?? string.Empty;
                _logger.Info("Successfully retrieved attribute: {AttributeName}", attributeName);
                return attribute;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to get attribute {AttributeName} from: {Selector}", attributeName, selector);
                throw;
            }
        }
    }
}
