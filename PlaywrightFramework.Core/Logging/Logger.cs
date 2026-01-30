using Serilog;
using Serilog.Events;
using PlaywrightFramework.Core.Interfaces;

namespace PlaywrightFramework.Core.Logging
{
    public class Logger : ILogger
    {
        private static Logger? _instance;
        private static readonly object _lock = new();
        private readonly ILogger _logger;

        private Logger()
        {
            var logFilePath = $"logs/test-execution-{DateTime.Now:yyyyMMdd-HHmmss}.log";

            _logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.Console(
                    outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
                .WriteTo.File(
                    logFilePath,
                    rollingInterval: RollingInterval.Day,
                    outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} {Level:u3}] {Message:lj}{NewLine}{Exception}")
                .CreateLogger();

            _logger.Information("Logger initialized. Log file: {LogFile}", logFilePath);
        }

        public static Logger Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        _instance ??= new Logger();
                    }
                }
                return _instance;
            }
        }

        public void Info(string message, params object[] args)
        {
            _logger.Information(message, args);
        }

        public void Debug(string message, params object[] args)
        {
            _logger.Debug(message, args);
        }

        public void Warning(string message, params object[] args)
        {
            _logger.Warning(message, args);
        }

        public void Error(string message, params object[] args)
        {
            _logger.Error(message, args);
        }

        public void Error(Exception ex, string message, params object[] args)
        {
            _logger.Error(ex, message, args);
        }

        public void Fatal(string message, params object[] args)
        {
            _logger.Fatal(message, args);
        }

        public void Fatal(Exception ex, string message, params object[] args)
        {
            _logger.Fatal(ex, message, args);
        }

        public void StepInfo(string stepName, string description = "")
        {
            var message = string.IsNullOrEmpty(description) 
                ? $"[STEP] {stepName}" 
                : $"[STEP] {stepName} - {description}";
            _logger.Information(message);
        }

        public void TestStart(string testName)
        {
            _logger.Information("========== TEST STARTED: {TestName} ==========", testName);
        }

        public void TestEnd(string testName, string status)
        {
            _logger.Information("========== TEST ENDED: {TestName} - Status: {Status} ==========", testName, status);
        }

        public void ApiRequest(string method, string url, string? body = null)
        {
            _logger.Information("[API REQUEST] {Method} {Url}", method, url);
            if (!string.IsNullOrEmpty(body))
            {
                _logger.Debug("[API REQUEST BODY] {Body}", body);
            }
        }

        public void ApiResponse(int statusCode, string? body = null)
        {
            _logger.Information("[API RESPONSE] Status: {StatusCode}", statusCode);
            if (!string.IsNullOrEmpty(body))
            {
                _logger.Debug("[API RESPONSE BODY] {Body}", body);
            }
        }
    }
}
