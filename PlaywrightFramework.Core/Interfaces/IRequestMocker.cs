using Microsoft.Playwright;
using PlaywrightFramework.Core.Helpers;

namespace PlaywrightFramework.Core.Interfaces
{
    /// <summary>
    /// Interface for API mocking and request interception
    /// Allows different mocking implementations
    /// </summary>
    public interface IRequestMocker
    {
        Task AddMockRoute(string urlPattern, object mockResponse, int statusCode = 200, 
            string method = "GET", Dictionary<string, string>? headers = null);
        Task AddMockRouteFromFile(string urlPattern, string filePath, int statusCode = 200, 
            string method = "GET");
        Task BlockRequest(string urlPattern);
        Task ModifyRequest(string urlPattern, Func<IRequest, Dictionary<string, string>> headerModifier);
        Task AddDelayToRoute(string urlPattern, int delayMilliseconds);
        Task InterceptAndModifyResponse(string urlPattern, Func<string, string> responseModifier);
        Task WaitForRequest(string urlPattern, int timeout = 30000);
        Task<IResponse> WaitForResponse(string urlPattern, int timeout = 30000);
        void EnableRequestLogging();
        List<RequestLog> GetRequestLogs();
        void ClearRequestLogs();
        Task ClearAllMocks();
    }
}
