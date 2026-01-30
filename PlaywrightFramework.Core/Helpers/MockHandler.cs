using Microsoft.Playwright;
using Newtonsoft.Json;
using PlaywrightFramework.Core.Interfaces;
using PlaywrightFramework.Core.Logging;
using System.Text.RegularExpressions;

namespace PlaywrightFramework.Core.Helpers
{
    public class MockHandler : IRequestMocker
    {
        private readonly IPage _page;
        private readonly ILogger _logger;
        private readonly Dictionary<string, MockRoute> _mockRoutes;
        private readonly List<RequestLog> _requestLogs;

        public MockHandler(IPage page)
        {
            _page = page;
            _logger = Logger.Instance;
            _mockRoutes = new Dictionary<string, MockRoute>();
            _requestLogs = new List<RequestLog>();
        }

        public async Task AddMockRoute(string urlPattern, object mockResponse, int statusCode = 200, 
            string method = "GET", Dictionary<string, string>? headers = null)
        {
            _logger.Info("Adding mock route for URL pattern: {UrlPattern}, Method: {Method}", urlPattern, method);

            var mockRoute = new MockRoute
            {
                UrlPattern = urlPattern,
                Method = method,
                StatusCode = statusCode,
                Response = mockResponse,
                Headers = headers ?? new Dictionary<string, string>()
            };

            _mockRoutes[urlPattern] = mockRoute;

            await _page.RouteAsync(urlPattern, async route =>
            {
                var request = route.Request;
                
                LogRequest(request);

                if (request.Method.Equals(method, StringComparison.OrdinalIgnoreCase))
                {
                    _logger.Info("Mocking response for: {Method} {Url}", method, request.Url);

                    var responseBody = mockResponse is string strResponse 
                        ? strResponse 
                        : JsonConvert.SerializeObject(mockResponse);

                    var routeOptions = new RouteFulfillOptions
                    {
                        Status = statusCode,
                        Body = responseBody,
                        Headers = new Dictionary<string, string>(mockRoute.Headers)
                        {
                            ["Content-Type"] = "application/json"
                        }
                    };

                    await route.FulfillAsync(routeOptions);
                    
                    LogResponse(request.Url, statusCode, responseBody);
                }
                else
                {
                    await route.ContinueAsync();
                }
            });
        }

        public async Task AddMockRouteFromFile(string urlPattern, string filePath, int statusCode = 200, 
            string method = "GET")
        {
            _logger.Info("Adding mock route from file: {FilePath}", filePath);

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"Mock response file not found: {filePath}");
            }

            var fileContent = await File.ReadAllTextAsync(filePath);
            await AddMockRoute(urlPattern, fileContent, statusCode, method);
        }

        public async Task BlockRequest(string urlPattern)
        {
            _logger.Info("Blocking requests to URL pattern: {UrlPattern}", urlPattern);

            await _page.RouteAsync(urlPattern, async route =>
            {
                _logger.Info("Blocking request: {Url}", route.Request.Url);
                await route.AbortAsync();
            });
        }

        public async Task ModifyRequest(string urlPattern, Func<IRequest, Dictionary<string, string>> headerModifier)
        {
            _logger.Info("Adding request modifier for URL pattern: {UrlPattern}", urlPattern);

            await _page.RouteAsync(urlPattern, async route =>
            {
                var request = route.Request;
                var modifiedHeaders = headerModifier(request);

                _logger.Info("Modifying request headers for: {Url}", request.Url);

                await route.ContinueAsync(new RouteContinueOptions
                {
                    Headers = modifiedHeaders
                });
            });
        }

        public async Task AddDelayToRoute(string urlPattern, int delayMilliseconds)
        {
            _logger.Info("Adding delay of {Delay}ms to URL pattern: {UrlPattern}", 
                delayMilliseconds, urlPattern);

            await _page.RouteAsync(urlPattern, async route =>
            {
                _logger.Info("Delaying request by {Delay}ms: {Url}", delayMilliseconds, route.Request.Url);
                await Task.Delay(delayMilliseconds);
                await route.ContinueAsync();
            });
        }

        public async Task InterceptAndModifyResponse(string urlPattern, 
            Func<string, string> responseModifier)
        {
            _logger.Info("Adding response interceptor for URL pattern: {UrlPattern}", urlPattern);

            await _page.RouteAsync(urlPattern, async route =>
            {
                var response = await route.FetchAsync();
                var body = await response.TextAsync();

                _logger.Info("Intercepting and modifying response for: {Url}", route.Request.Url);

                var modifiedBody = responseModifier(body);

                await route.FulfillAsync(new RouteFulfillOptions
                {
                    Response = response,
                    Body = modifiedBody
                });
            });
        }

        public async Task WaitForRequest(string urlPattern, int timeout = 30000)
        {
            _logger.Info("Waiting for request matching pattern: {UrlPattern}", urlPattern);

            var regex = new Regex(urlPattern);
            var request = await _page.WaitForRequestAsync(
                request => regex.IsMatch(request.Url),
                new PageWaitForRequestOptions { Timeout = timeout }
            );

            _logger.Info("Request detected: {Url}", request.Url);
        }

        public async Task<IResponse> WaitForResponse(string urlPattern, int timeout = 30000)
        {
            _logger.Info("Waiting for response matching pattern: {UrlPattern}", urlPattern);

            var regex = new Regex(urlPattern);
            var response = await _page.WaitForResponseAsync(
                response => regex.IsMatch(response.Url),
                new PageWaitForResponseOptions { Timeout = timeout }
            );

            _logger.Info("Response detected: {Url}, Status: {Status}", response.Url, response.Status);
            return response;
        }

        public void EnableRequestLogging()
        {
            _logger.Info("Enabling request/response logging");

            _page.Request += (_, request) => LogRequest(request);
            _page.Response += (_, response) => LogResponse(response.Url, response.Status, "");
        }

        private void LogRequest(IRequest request)
        {
            var requestLog = new RequestLog
            {
                Url = request.Url,
                Method = request.Method,
                Timestamp = DateTime.Now,
                Headers = request.Headers
            };

            _requestLogs.Add(requestLog);
            _logger.ApiRequest(request.Method, request.Url);
        }

        private void LogResponse(string url, int statusCode, string body)
        {
            var responseLog = _requestLogs.FirstOrDefault(r => r.Url == url && r.StatusCode == 0);
            if (responseLog != null)
            {
                responseLog.StatusCode = statusCode;
                responseLog.ResponseBody = body;
            }

            _logger.ApiResponse(statusCode, body.Length > 500 ? body[..500] + "..." : body);
        }

        public List<RequestLog> GetRequestLogs() => _requestLogs;

        public void ClearRequestLogs() => _requestLogs.Clear();

        public async Task ClearAllMocks()
        {
            _logger.Info("Clearing all mock routes");
            await _page.UnrouteAllAsync();
            _mockRoutes.Clear();
        }
    }

    public class MockRoute
    {
        public string UrlPattern { get; set; } = string.Empty;
        public string Method { get; set; } = "GET";
        public int StatusCode { get; set; } = 200;
        public object Response { get; set; } = new { };
        public Dictionary<string, string> Headers { get; set; } = new();
    }

    public class RequestLog
    {
        public string Url { get; set; } = string.Empty;
        public string Method { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public IDictionary<string, string> Headers { get; set; } = new Dictionary<string, string>();
        public int StatusCode { get; set; }
        public string ResponseBody { get; set; } = string.Empty;
    }
}
