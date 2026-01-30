using NUnit.Framework;
using PlaywrightFramework.Core.Attributes;
using PlaywrightFramework.Core.Base;

namespace PlaywrightFramework.Tests.Tests
{
    [TestFixture]
    [Parallelizable(ParallelScope.All)]
    public class SampleTests : BaseTest
    {
        [Test]
        [Category("Smoke")]
        [ZephyrTestCase("TEST-001")]
        public async Task Test_NavigationAndSearch()
        {
            Reporter.LogInfo("Starting navigation and search test");
            Reporter.AssignCategory("Smoke");
            Reporter.AssignAuthor("Automation Team");

            try
            {
                // Navigate to website
                var baseUrl = Config.GetEnvironmentUrl();
                await PlaywrightHelper!.NavigateAsync(baseUrl);
                Reporter.LogPass($"Navigated to {baseUrl}");

                // Take screenshot
                var screenshotPath = await CaptureScreenshot("homepage");
                Reporter.AttachScreenshot(screenshotPath, "Homepage");

                // Example: Search functionality
                await PlaywrightHelper.FillAsync("#search-input", "Playwright", "Search input");
                await PlaywrightHelper.ClickAsync("#search-button", "Search button");
                Reporter.LogPass("Search executed successfully");

                // Wait for results
                await PlaywrightHelper.WaitForSelectorAsync(".search-results");
                var resultsVisible = await PlaywrightHelper.IsVisibleAsync(".search-results");
                
                Assert.That(resultsVisible, Is.True, "Search results should be visible");
                Reporter.LogPass("Search results are displayed");
            }
            catch (Exception ex)
            {
                Reporter.LogFail(ex);
                throw;
            }
        }

        [Test]
        [Category("API")]
        [ZephyrTestCase("TEST-002")]
        public async Task Test_WithMockedApiResponse()
        {
            Reporter.LogInfo("Starting test with mocked API response");
            Reporter.AssignCategory("API");

            try
            {
                // Setup mock response
                var mockData = new
                {
                    status = "success",
                    data = new[]
                    {
                        new { id = 1, name = "Item 1" },
                        new { id = 2, name = "Item 2" }
                    }
                };

                await MockHandler!.AddMockRoute("**/api/items", mockData, 200, "GET");
                Reporter.LogInfo("Mock route configured for /api/items");

                // Navigate to page
                var baseUrl = Config.GetEnvironmentUrl();
                await PlaywrightHelper!.NavigateAsync($"{baseUrl}/items");

                // Verify mocked data is displayed
                await PlaywrightHelper.WaitForSelectorAsync(".item");
                var items = await PlaywrightHelper.GetElementsAsync(".item");
                
                Assert.That(items.Count, Is.EqualTo(2), "Should display 2 mocked items");
                Reporter.LogPass("Mocked API response verified successfully");
            }
            catch (Exception ex)
            {
                Reporter.LogFail(ex);
                throw;
            }
        }

        [Test]
        [Category("Regression")]
        [ZephyrTestCase("TEST-003")]
        public async Task Test_FormSubmission()
        {
            Reporter.LogInfo("Starting form submission test");
            Reporter.AssignCategory("Regression");

            try
            {
                // Navigate to form page
                var baseUrl = Config.GetEnvironmentUrl();
                await PlaywrightHelper!.NavigateAsync($"{baseUrl}/contact");
                Reporter.LogPass("Navigated to contact form");

                // Fill form fields
                await PlaywrightHelper.FillAsync("#name", "Test User", "Name field");
                await PlaywrightHelper.FillAsync("#email", "test@example.com", "Email field");
                await PlaywrightHelper.FillAsync("#message", "This is a test message", "Message field");
                Reporter.LogInfo("Form fields filled");

                // Take screenshot before submission
                var beforeSubmit = await CaptureScreenshot("before-submit");
                Reporter.AttachScreenshot(beforeSubmit, "Before Submit");

                // Submit form
                await PlaywrightHelper.ClickAsync("#submit-button", "Submit button");
                Reporter.LogInfo("Form submitted");

                // Wait for success message
                await PlaywrightHelper.WaitForSelectorAsync(".success-message");
                var successMessage = await PlaywrightHelper.GetTextAsync(".success-message");
                
                Assert.That(successMessage, Does.Contain("success").IgnoreCase);
                Reporter.LogPass($"Form submitted successfully: {successMessage}");

                // Take screenshot after submission
                var afterSubmit = await CaptureScreenshot("after-submit");
                Reporter.AttachScreenshot(afterSubmit, "After Submit");
            }
            catch (Exception ex)
            {
                Reporter.LogFail(ex);
                throw;
            }
        }

        [Test]
        [Category("API")]
        [ZephyrTestCase("TEST-004")]
        public async Task Test_RequestInterception()
        {
            Reporter.LogInfo("Starting request interception test");
            
            try
            {
                // Enable request logging
                MockHandler!.EnableRequestLogging();

                // Block analytics requests
                await MockHandler.BlockRequest("**/analytics/**");
                Reporter.LogInfo("Analytics requests blocked");

                // Add delay to specific API calls
                await MockHandler.AddDelayToRoute("**/api/slow-endpoint", 2000);
                Reporter.LogInfo("Delay added to slow endpoint");

                // Navigate to page
                var baseUrl = Config.GetEnvironmentUrl();
                await PlaywrightHelper!.NavigateAsync(baseUrl);

                // Wait for specific API response
                var response = await MockHandler.WaitForResponse("**/api/data", 10000);
                
                Assert.That(response.Status, Is.EqualTo(200));
                Reporter.LogPass($"API response received with status: {response.Status}");

                // Get request logs
                var logs = MockHandler.GetRequestLogs();
                Reporter.LogInfo($"Total requests logged: {logs.Count}");

                foreach (var log in logs.Take(5))
                {
                    Reporter.LogDebug($"Request: {log.Method} {log.Url} - Status: {log.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                Reporter.LogFail(ex);
                throw;
            }
        }

        [Test]
        [Category("Smoke")]
        public async Task Test_MultipleElements()
        {
            Reporter.LogInfo("Testing interaction with multiple elements");

            try
            {
                var baseUrl = Config.GetEnvironmentUrl();
                await PlaywrightHelper!.NavigateAsync($"{baseUrl}/products");

                // Get all product elements
                var products = await PlaywrightHelper.GetElementsAsync(".product-card");
                Reporter.LogInfo($"Found {products.Count} products");

                Assert.That(products.Count, Is.GreaterThan(0), "Should have at least one product");

                // Interact with first product
                if (products.Count > 0)
                {
                    await products[0].ClickAsync();
                    await PlaywrightHelper.WaitForSelectorAsync(".product-details");
                    
                    var productName = await PlaywrightHelper.GetTextAsync(".product-name");
                    Reporter.LogPass($"Successfully opened product: {productName}");
                }
            }
            catch (Exception ex)
            {
                Reporter.LogFail(ex);
                throw;
            }
        }

        [Test]
        [Category("DI")]
        [Description("Demonstrates accessing services from DI container using interfaces")]
        public async Task Test_AccessingServicesFromContainer()
        {
            Reporter.LogInfo("Demonstrating DI container usage with interfaces");

            try
            {
                // Access Logger interface from container
                var logger = GetService<Core.Interfaces.ILogger>();
                logger.Info("Accessed ILogger interface from DI container");

                // Access Configuration interface from container
                var configManager = GetService<Core.Interfaces.IConfigurationManager>();
                var testSettings = configManager.GetTestSettings();
                
                Reporter.LogInfo($"Environment: {testSettings.Environment}");
                Reporter.LogInfo($"Browser: {testSettings.Browser}");

                // Your test logic here
                await PlaywrightHelper!.NavigateAsync(Config.GetEnvironmentUrl());
                
                Reporter.LogPass("Successfully accessed services from container using interfaces");
            }
            catch (Exception ex)
            {
                Reporter.LogFail(ex);
                throw;
            }
        }
    }
}
