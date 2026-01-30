using Newtonsoft.Json;
using PlaywrightFramework.Core.Configuration;
using PlaywrightFramework.Core.Interfaces;
using PlaywrightFramework.Core.Logging;
using RestSharp;
using System.Security.Cryptography;
using System.Text;

namespace PlaywrightFramework.Core.Integrations
{
    public class ZephyrScaleHelper : ITestManagementIntegration
    {
        private readonly ZephyrConfig _config;
        private readonly ILogger _logger;
        private readonly RestClient _client;

        public ZephyrScaleHelper()
        {
            _config = ConfigurationManager.Instance.GetZephyrConfig();
            _logger = Logger.Instance;
            _client = new RestClient(_config.BaseUrl);
        }

        public async Task<string> CreateTestCycle(string cycleName, string? description = null)
        {
            _logger.Info("Creating Zephyr test cycle: {CycleName}", cycleName);

            var request = new RestRequest("/testcycles", Method.Post);
            AddAuthHeaders(request);

            var body = new
            {
                projectKey = _config.ProjectKey,
                name = cycleName,
                description = description ?? $"Test cycle created on {DateTime.Now:yyyy-MM-dd HH:mm:ss}"
            };

            request.AddJsonBody(body);

            try
            {
                var response = await _client.ExecuteAsync(request);
                
                if (response.IsSuccessful && response.Content != null)
                {
                    var result = JsonConvert.DeserializeObject<dynamic>(response.Content);
                    var cycleKey = result?.key?.ToString() ?? string.Empty;
                    _logger.Info("Test cycle created successfully. Key: {CycleKey}", cycleKey);
                    return cycleKey;
                }
                else
                {
                    _logger.Error("Failed to create test cycle. Status: {StatusCode}, Error: {Error}", 
                        response.StatusCode, response.ErrorMessage);
                    throw new Exception($"Failed to create test cycle: {response.ErrorMessage}");
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error creating test cycle");
                throw;
            }
        }

        public async Task<bool> UpdateTestExecution(string testCaseKey, string status, string? comment = null, 
            List<string>? attachments = null)
        {
            _logger.Info("Updating test execution for test case: {TestCaseKey} with status: {Status}", 
                testCaseKey, status);

            var request = new RestRequest("/testexecutions", Method.Post);
            AddAuthHeaders(request);

            var body = new
            {
                projectKey = _config.ProjectKey,
                testCaseKey = testCaseKey,
                statusName = status,
                comment = comment,
                executedById = GetCurrentUserId(),
                executionTime = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
            };

            request.AddJsonBody(body);

            try
            {
                var response = await _client.ExecuteAsync(request);
                
                if (response.IsSuccessful)
                {
                    _logger.Info("Test execution updated successfully for: {TestCaseKey}", testCaseKey);
                    
                    // Upload attachments if provided
                    if (attachments != null && attachments.Count > 0 && response.Content != null)
                    {
                        var result = JsonConvert.DeserializeObject<dynamic>(response.Content);
                        var executionKey = result?.key?.ToString();
                        
                        if (!string.IsNullOrEmpty(executionKey))
                        {
                            await UploadAttachments(executionKey, attachments);
                        }
                    }
                    
                    return true;
                }
                else
                {
                    _logger.Error("Failed to update test execution. Status: {StatusCode}, Error: {Error}", 
                        response.StatusCode, response.ErrorMessage);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error updating test execution for: {TestCaseKey}", testCaseKey);
                return false;
            }
        }

        public async Task<bool> UpdateTestExecutionInCycle(string cycleKey, string testCaseKey, 
            string status, string? comment = null)
        {
            _logger.Info("Updating test execution in cycle {CycleKey} for test case: {TestCaseKey}", 
                cycleKey, testCaseKey);

            var request = new RestRequest("/testexecutions", Method.Post);
            AddAuthHeaders(request);

            var body = new
            {
                projectKey = _config.ProjectKey,
                testCaseKey = testCaseKey,
                testCycleKey = cycleKey,
                statusName = status,
                comment = comment,
                executionTime = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
            };

            request.AddJsonBody(body);

            try
            {
                var response = await _client.ExecuteAsync(request);
                
                if (response.IsSuccessful)
                {
                    _logger.Info("Test execution in cycle updated successfully");
                    return true;
                }
                else
                {
                    _logger.Error("Failed to update test execution in cycle. Status: {StatusCode}", 
                        response.StatusCode);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error updating test execution in cycle");
                return false;
            }
        }

        private async Task UploadAttachments(string executionKey, List<string> attachments)
        {
            foreach (var attachment in attachments)
            {
                if (!File.Exists(attachment))
                {
                    _logger.Warning("Attachment file not found: {Attachment}", attachment);
                    continue;
                }

                var request = new RestRequest($"/testexecutions/{executionKey}/attachments", Method.Post);
                AddAuthHeaders(request);

                request.AddFile("file", attachment);

                try
                {
                    var response = await _client.ExecuteAsync(request);
                    
                    if (response.IsSuccessful)
                    {
                        _logger.Info("Attachment uploaded successfully: {Attachment}", Path.GetFileName(attachment));
                    }
                    else
                    {
                        _logger.Error("Failed to upload attachment: {Attachment}", Path.GetFileName(attachment));
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Error uploading attachment: {Attachment}", attachment);
                }
            }
        }

        private void AddAuthHeaders(RestRequest request)
        {
            request.AddHeader("Authorization", $"Bearer {GenerateJWT()}");
            request.AddHeader("Content-Type", "application/json");
        }

        private string GenerateJWT()
        {
            // Implement JWT generation based on Zephyr Scale API requirements
            // This is a placeholder - actual implementation depends on your Zephyr Scale version
            var payload = new
            {
                accessKey = _config.AccessKey,
                iat = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                exp = DateTimeOffset.UtcNow.AddMinutes(30).ToUnixTimeSeconds()
            };

            var payloadJson = JsonConvert.SerializeObject(payload);
            var encodedPayload = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));

            var header = new { alg = "HS256", typ = "JWT" };
            var headerJson = JsonConvert.SerializeObject(header);
            var encodedHeader = Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson));

            var message = $"{encodedHeader}.{encodedPayload}";
            var signature = ComputeHmacSha256(message, _config.SecretKey);

            return $"{message}.{signature}";
        }

        private string ComputeHmacSha256(string message, string secret)
        {
            var keyBytes = Encoding.UTF8.GetBytes(secret);
            var messageBytes = Encoding.UTF8.GetBytes(message);

            using var hmac = new HMACSHA256(keyBytes);
            var hashBytes = hmac.ComputeHash(messageBytes);
            return Base64UrlEncode(hashBytes);
        }

        private string Base64UrlEncode(byte[] input)
        {
            return Convert.ToBase64String(input)
                .Replace('+', '-')
                .Replace('/', '_')
                .Replace("=", "");
        }

        private string GetCurrentUserId()
        {
            // Return the current user ID - this should be configured
            return "automation-user";
        }
    }

    public class TestExecutionStatus
    {
        public const string Pass = "Pass";
        public const string Fail = "Fail";
        public const string Blocked = "Blocked";
        public const string NotExecuted = "Not Executed";
        public const string InProgress = "In Progress";
    }
}
