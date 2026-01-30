using NUnit.Framework;

namespace PlaywrightFramework.Core.Attributes
{
    /// <summary>
    /// Custom attribute to mark tests with Zephyr Scale test case keys
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class ZephyrTestCaseAttribute : PropertyAttribute
    {
        public ZephyrTestCaseAttribute(string testCaseKey) 
            : base("ZephyrTestCaseKey", testCaseKey)
        {
            TestCaseKey = testCaseKey;
        }

        public string TestCaseKey { get; }
    }
}
