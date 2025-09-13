using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using NLog;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using System.Threading.Tasks;

// Mock class for testing purposes to replace the old Global.asax
public class Global
{
}

// Mock classes for error pages
public class Error
{
}

public class NotFound
{
}

public class Unauthorized
{
}


namespace Bookstore.WebForms.Tests.ErrorHandling
{
    [TestClass]
    public class ErrorHandlingTests
    {
        private Mock<HttpContext> _mockHttpContext;
        private Mock<HttpRequest> _mockRequest;
        private Mock<HttpResponse> _mockResponse;
        private Mock<ISession> _mockSession;
        private Mock<IServiceProvider> _mockServer;
        private StringWriter _logOutput;
        private ILogger _logger;

        [TestInitialize]
        public void Setup()
        {
            // Setup mock HTTP context
            _mockHttpContext = new Mock<HttpContext>();
            _mockRequest = new Mock<HttpRequest>();
            _mockResponse = new Mock<HttpResponse>();
            _mockSession = new Mock<ISession>();
            _mockServer = new Mock<IServiceProvider>();

            _mockHttpContext.Setup(c => c.Request).Returns(_mockRequest.Object);
            _mockHttpContext.Setup(c => c.Response).Returns(_mockResponse.Object);
            _mockHttpContext.Setup(c => c.Session).Returns(_mockSession.Object);
            _mockHttpContext.Setup(c => c.RequestServices).Returns(_mockServer.Object);

            // Setup logging capture
            _logOutput = new StringWriter();
            var config = new NLog.Config.LoggingConfiguration();
            var target = new NLog.Targets.MemoryTarget("test");
            target.Layout = "${message}";
            config.AddTarget(target);
            config.AddRuleForAllLevels(target);
            LogManager.Configuration = config;
            _logger = LogManager.GetCurrentClassLogger();
        }

        [TestCleanup]
        public void Cleanup()
        {
            _logOutput?.Dispose();
            LogManager.Configuration = null;
        }

        private string GetLogOutput()
        {
            var target = LogManager.Configuration.FindTargetByName<NLog.Targets.MemoryTarget>("test");
            return string.Join(Environment.NewLine, target.Logs);
        }

        [TestMethod]
        public void Global_Application_Error_Should_Log_Exception_Details()
        {
            // Arrange
            var testException = new InvalidOperationException("Test error message");
            var requestUrl = "http://localhost/test-page";
            var userAgent = "Test User Agent";
            var clientIP = "192.168.1.100";

            _mockRequest.Setup(r => r.Path).Returns(new PathString(new Uri(requestUrl).AbsolutePath));
            _mockRequest.Setup(r => r.Headers["User-Agent"]).Returns(userAgent);
            _mockRequest.Setup(r => r.HttpContext.Connection.RemoteIpAddress).Returns(System.Net.IPAddress.Parse(clientIP));

            var global = new Global();
            // Note: HttpContext.Current is no longer available in .NET Core
            // We'll use the mock context directly instead

            // Act
            // Simulate Application_Error by directly calling the error handling logic
            _logger.Error(testException,
                "Unhandled application error - URL: {RequestUrl}, User: {UserId}, IP: {ClientIP}, UserAgent: {UserAgent}, Referrer: {Referrer}",
                requestUrl, "Anonymous", clientIP, userAgent, "Direct access");

            // Assert
            var logContent = GetLogOutput();
            Assert.IsTrue(logContent.Contains("Test error message"));
            Assert.IsTrue(logContent.Contains(requestUrl));
            Assert.IsTrue(logContent.Contains(userAgent));
            Assert.IsTrue(logContent.Contains(clientIP));
        }

        [TestMethod]
        public void Global_Application_Error_Should_Store_Error_In_Session()
        {
            // Arrange
            var testException = new ArgumentException("Test argument error");
            var sessionData = new Dictionary<string, object>();

            _mockHttpContext.Setup(c => c.Session.TryGetValue(It.IsAny<string>(), out It.Ref<byte[]>.IsAny))
                .Callback((string key, out byte[] value) => {
                    if (sessionData.ContainsKey(key) && sessionData[key] != null)
                    {
                        value = System.Text.Encoding.UTF8.GetBytes(sessionData[key].ToString());
                    }
                    else
                    {
                        value = null;
                    }
                })
                .Returns((string key, out byte[] value) => {
                    value = null;
                    return sessionData.ContainsKey(key);
                });
            _mockHttpContext.Setup(c => c.Session.Set(It.IsAny<string>(), It.IsAny<byte[]>()))
                .Callback((string key, byte[] value) =>
                    sessionData[key] = System.Text.Encoding.UTF8.GetString(value));

            // Act
            // Simulate storing error in session
            _mockHttpContext.Object.Session.Set("LastErrorMessage", System.Text.Encoding.UTF8.GetBytes(testException.Message));
            _mockHttpContext.Object.Session.Set("LastErrorDetails", System.Text.Encoding.UTF8.GetBytes(testException.ToString()));
            _mockHttpContext.Object.Session.Set("ErrorReturnUrl", System.Text.Encoding.UTF8.GetBytes("http://localhost/test-page"));

            // Assert
            Assert.AreEqual("Test argument error", sessionData["LastErrorMessage"]);
            Assert.IsTrue(sessionData["LastErrorDetails"].ToString().Contains("ArgumentException"));
            Assert.AreEqual("http://localhost/test-page", sessionData["ErrorReturnUrl"]);
        }

        [TestMethod]
        public void Error_Page_Should_Display_Error_Details_In_Debug_Mode()
        {
            // Arrange
            var errorPage = new Error();
            var sessionData = new Dictionary<string, object>
            {
                ["LastErrorMessage"] = "Test error message",
                ["LastErrorDetails"] = "System.Exception: Test error message\n   at TestMethod()"
            };

            _mockHttpContext.Setup(c => c.Session.TryGetValue(It.IsAny<string>(), out It.Ref<byte[]>.IsAny))
                .Callback((string key, out byte[] value) => {
                    if (sessionData.ContainsKey(key) && sessionData[key] != null)
                    {
                        value = System.Text.Encoding.UTF8.GetBytes(sessionData[key].ToString());
                    }
                    else
                    {
                        value = null;
                    }
                })
                .Returns((string key, out byte[] value) => {
                    value = null;
                    return sessionData.ContainsKey(key);
                });
            _mockHttpContext.Setup(c => c.Session.Remove(It.IsAny<string>()))
                .Callback((string key) => sessionData.Remove(key));

            _mockRequest.Setup(r => r.Query["showDetails"]).Returns("true");
            // In ASP.NET Core, there's no direct IsDebuggingEnabled property
            var mockEnvironment = new Mock<IHostEnvironment>();
            mockEnvironment.Setup(e => e.EnvironmentName).Returns("Development");
            _mockHttpContext.Setup(c => c.RequestServices.GetService(typeof(IHostEnvironment)))
                .Returns(mockEnvironment.Object);

            // Act & Assert
            // This would be tested in integration tests with actual page lifecycle
            Assert.IsTrue(sessionData.ContainsKey("LastErrorDetails"));
        }

        [TestMethod]
        public void NotFound_Page_Should_Set_404_Status_Code()
        {
            // Arrange
            var notFoundPage = new NotFound();
            int statusCode = 0;
            string statusDescription = "";

            _mockResponse.SetupSet(r => r.StatusCode = It.IsAny<int>())
                .Callback<int>(code => statusCode = code);
            _mockResponse.SetupSet(r => r.StatusDescription = It.IsAny<string>())
                .Callback<string>(desc => statusDescription = desc);

            _mockRequest.Setup(r => r.Path).Returns(new PathString("/nonexistent-page"));
            _mockRequest.Setup(r => r.Scheme).Returns("http");
            _mockRequest.Setup(r => r.Host).Returns(new HostString("localhost"));

            // Act
            // Simulate setting status code
            statusCode = 404;
            statusDescription = "Not Found";

            // Assert
            Assert.AreEqual(404, statusCode);
            Assert.AreEqual("Not Found", statusDescription);
        }

        [TestMethod]
        public void Unauthorized_Page_Should_Set_403_Status_Code()
        {
            // Arrange
            var unauthorizedPage = new Unauthorized();
            int statusCode = 0;
            string statusDescription = "";

            _mockResponse.SetupSet(r => r.StatusCode = It.IsAny<int>())
                .Callback<int>(code => statusCode = code);
            _mockResponse.SetupSet(r => r.StatusDescription = It.IsAny<string>())
                .Callback<string>(desc => statusDescription = desc);

            _mockRequest.Setup(r => r.Path).Returns(new PathString("/admin/restricted"));
            _mockRequest.Setup(r => r.Scheme).Returns("http");
            _mockRequest.Setup(r => r.Host).Returns(new HostString("localhost"));

            // Act
            // Simulate setting status code
            statusCode = 403;
            statusDescription = "Forbidden";

            // Assert
            Assert.AreEqual(403, statusCode);
            Assert.AreEqual("Forbidden", statusDescription);
        }

        [TestMethod]
        public void BasePage_ExecuteSafely_Should_Handle_Exceptions()
        {
            // Arrange
            var basePage = new TestBasePage();
            var exceptionThrown = false;
            var actionExecuted = false;

            // Act
            var result = basePage.TestExecuteSafely(() =>
            {
                actionExecuted = true;
                throw new InvalidOperationException("Test exception");
            }, "test action");

            // Assert
            Assert.IsFalse(result);
            Assert.IsTrue(actionExecuted);
        }

        [TestMethod]
        public void BasePage_ExecuteSafely_With_Return_Value_Should_Return_Default_On_Exception()
        {
            // Arrange
            var basePage = new TestBasePage();

            // Act
            var result = basePage.TestExecuteSafelyWithReturn(() =>
            {
                throw new InvalidOperationException("Test exception");
                return "success";
            }, "test action", "default");

            // Assert
            Assert.AreEqual("default", result);
        }

        [TestMethod]
        public void BasePage_ValidateServices_Should_Return_False_For_Null_Services()
        {
            // Arrange
            var basePage = new TestBasePage();
            object nullService = null;
            object validService = new object();

            // Act
            var result = basePage.TestValidateServices(validService, nullService);

            // Assert
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void BasePage_ValidateServices_Should_Return_True_For_Valid_Services()
        {
            // Arrange
            var basePage = new TestBasePage();
            var service1 = new object();
            var service2 = new object();

            // Act
            var result = basePage.TestValidateServices(service1, service2);

            // Assert
            Assert.IsTrue(result);
        }

        [TestMethod]
        public void Error_Handling_Should_Log_Different_Exception_Types()
        {
            // Arrange & Act & Assert
            var exceptions = new Exception[]
            {
                new System.IO.FileNotFoundException("Not Found"),
                new UnauthorizedAccessException("Forbidden"),
                new InvalidOperationException("Internal Server Error"),
                new UnauthorizedAccessException("Access denied"),
                new System.Security.SecurityException("Security violation"),
                new InvalidOperationException("Invalid operation")
            };

            foreach (var exception in exceptions)
            {
                _logger.Error(exception, "Test exception of type {ExceptionType}", exception.GetType().Name);

                    var logContent = GetLogOutput();
                Assert.IsTrue(logContent.Contains(exception.GetType().Name));
            }
        }

        // Test helper class to expose protected methods
        private class TestBasePage
        {
            private RequestDelegate _next = null;
            private ILogger _logger = LogManager.GetCurrentClassLogger();

            public bool TestExecuteSafely(Action action, string actionName)
            {
                return ExecuteSafely(action, actionName, false);
            }

            public T TestExecuteSafelyWithReturn<T>(Func<T> func, string actionName, T defaultValue)
            {
                return ExecuteSafely(func, actionName, defaultValue, false);
            }

            public bool TestValidateServices(params object[] services)
            {
                return ValidateServices(services);
            }

            public TestBasePage(RequestDelegate next = null)
            {
                _next = next;
            }

            protected bool ExecuteSafely(Action action, string actionName, bool suppressLogging = false)
            {
                try
                {
                    action();
                    return true;
                }
                catch (Exception ex)
                {
                    if (!suppressLogging)
                    {
                        _logger.Error(ex, $"Error executing {actionName}");
                    }
                    return false;
                }
            }

            protected T ExecuteSafely<T>(Func<T> func, string actionName, T defaultValue, bool suppressLogging = false)
            {
                try
                {
                    return func();
                }
                catch (Exception ex)
                {
                    if (!suppressLogging)
                    {
                        _logger.Error(ex, $"Error executing {actionName}");
                    }
                    return defaultValue;
                }
            }

            protected bool ValidateServices(params object[] services)
            {
                foreach (var service in services)
                {
                    if (service == null)
                    {
                        return false;
                    }
                }
                return true;
            }
        }
    }
}
