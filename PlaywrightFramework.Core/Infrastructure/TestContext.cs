using Microsoft.Playwright;
using PlaywrightFramework.Core.Interfaces;

namespace PlaywrightFramework.Core.Infrastructure
{
    /// <summary>
    /// Holds test-specific instances that are created per test
    /// This is used to store IPage, Browser, Context, and related helpers
    /// Follows Single Responsibility Principle - manages test state only
    /// </summary>
    public class TestContext
    {
        private static readonly ThreadLocal<TestContext> _threadLocalContext = new();

        public IPlaywright? Playwright { get; set; }
        public IBrowser? Browser { get; set; }
        public IBrowserContext? Context { get; set; }
        public IPage? Page { get; set; }
        public IPlaywrightActions? PlaywrightHelper { get; set; }
        public IRequestMocker? MockHandler { get; set; }
        public string? CurrentTestName { get; set; }
        public string? ZephyrTestCaseKey { get; set; }
        public List<string> Screenshots { get; set; } = new();

        public static TestContext Current
        {
            get
            {
                if (_threadLocalContext.Value == null)
                {
                    _threadLocalContext.Value = new TestContext();
                }
                return _threadLocalContext.Value;
            }
            set => _threadLocalContext.Value = value;
        }

        public void Reset()
        {
            Playwright = null;
            Browser = null;
            Context = null;
            Page = null;
            PlaywrightHelper = null;
            MockHandler = null;
            CurrentTestName = null;
            ZephyrTestCaseKey = null;
            Screenshots.Clear();
        }

        public static void ResetCurrent()
        {
            _threadLocalContext.Value = null;
        }
    }
}
