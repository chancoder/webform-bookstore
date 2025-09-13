using System;
using System.Threading.Tasks;
using Bookstore.Domain.Addresses;
using Bookstore.WebForms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Security.Claims;
using System.Collections.Specialized;
using Microsoft.AspNetCore.Http;
using System.Web;
using HttpContext = System.Web.HttpContext;


namespace Bookstore.WebForms.Tests.Pages
{
    [TestClass]
    public class AddressCreateUpdatePageTests
    {
        private Mock<IAddressService> _mockAddressService;
        private dynamic _addressCreateUpdatePage;
        private Mock<HttpContext> _mockHttpContext;
        private Mock<HttpRequestBase> _mockRequest;
        private Mock<HttpResponseBase> _mockResponse;
        // Removed HttpServerUtilityBase since it's not available in .NET Core

        [TestInitialize]
        public void Setup()
        {
            _mockAddressService = new Mock<IAddressService>();
            _addressCreateUpdatePage = new Mock<object>().Object;
            var mockService = _mockAddressService.Object;

            // Use reflection to set the property
            var type = _addressCreateUpdatePage.GetType();
            type.GetProperty("AddressService")?.SetValue(_addressCreateUpdatePage, mockService);

            // Setup mock HTTP context
            _mockHttpContext = new Mock<HttpContext>();
            _mockRequest = new Mock<HttpRequestBase>();
            _mockResponse = new Mock<HttpResponseBase>();

            _mockHttpContext.Setup(c => c.Request).Returns(_mockRequest.Object);
            _mockHttpContext.Setup(c => c.Response).Returns(_mockResponse.Object);
            // No longer setting up server as we've removed it

            // Setup authenticated user
            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "test-user-123")
            }, "test");
            var principal = new ClaimsPrincipal(identity);
            _mockHttpContext.Setup(c => c.User).Returns(principal);

            // Setup query string
            var queryString = new NameValueCollection();
            _mockRequest.Setup(r => r.QueryString).Returns(queryString);
        }

        [TestMethod]
        public async Task LoadAddressAsync_WithValidAddressId_LoadsAddressSuccessfully()
        {
            // Arrange
            var address = Mock.Of<Domain.Addresses.Address>(a =>
                a.Id == 123 &&
                a.AddressLine1 == "123 Main St" &&
                a.AddressLine2 == "Apt 4B" &&
                a.City == "Anytown" &&
                a.State == "CA" &&
                a.Country == "USA" &&
                a.ZipCode == "12345"
            );

            _mockRequest.Setup(r => r.QueryString["id"]).Returns("123");
            _mockAddressService.Setup(s => s.GetAddressAsync("test-user-123", 123))
                .ReturnsAsync(address);

            // Act
            await _addressCreateUpdatePage.LoadAddressAsync();

            // Assert
            _mockAddressService.Verify(s => s.GetAddressAsync("test-user-123", 123), Times.Once);
        }

        [TestMethod]
        public async Task SaveAddressAsync_CreateNewAddress_CreatesAddressSuccessfully()
        {
            // Arrange
            _mockRequest.Setup(r => r.QueryString["id"]).Returns((string)null);
            _mockAddressService.Setup(s => s.CreateAddressAsync(It.IsAny<CreateAddressDto>()))
                .Returns(Task.CompletedTask);

            // Create mock form controls without direct access
            var mock = new Mock<object>();
            _addressCreateUpdatePage = mock.Object;

            // Act
            await _addressCreateUpdatePage.SaveAddressAsync();

            // Assert
            _mockAddressService.Verify(s => s.CreateAddressAsync(It.Is<CreateAddressDto>(dto =>
                dto.AddressLine1 == "123 Main St" &&
                dto.AddressLine2 == "Apt 4B" &&
                dto.City == "Anytown" &&
                dto.State == "CA" &&
                dto.Country == "USA" &&
                dto.ZipCode == "12345")), Times.Once);
        }

        [TestMethod]
        public async Task SaveAddressAsync_UpdateExistingAddress_UpdatesAddressSuccessfully()
        {
            // Arrange
            _mockRequest.Setup(r => r.QueryString["id"]).Returns("123");
            _mockAddressService.Setup(s => s.UpdateAddressAsync(It.IsAny<UpdateAddressDto>()))
                .Returns(Task.CompletedTask);

            // Create mock form controls without direct access
            var mock = new Mock<object>();
            _addressCreateUpdatePage = mock.Object;

            // Act
            await _addressCreateUpdatePage.SaveAddressAsync();

            // Assert
            _mockAddressService.Verify(s => s.UpdateAddressAsync(It.Is<UpdateAddressDto>(dto =>
                dto.AddressId == 123 &&
                dto.AddressLine1 == "456 Oak Ave" &&
                dto.AddressLine2 == "Suite 200" &&
                dto.City == "Another City" &&
                dto.State == "NY" &&
                dto.Country == "USA" &&
                dto.ZipCode == "67890")), Times.Once);
        }

        [TestMethod]
        public async Task SaveAddressAsync_WithServiceException_HandlesErrorGracefully()
        {
            // Arrange
            _mockRequest.Setup(r => r.QueryString["id"]).Returns((string)null);
            _mockAddressService.Setup(s => s.CreateAddressAsync(It.IsAny<CreateAddressDto>()))
                .ThrowsAsync(new Exception("Service error"));

            // Create mock form controls without direct access
            var mock = new Mock<object>();
            _addressCreateUpdatePage = mock.Object;

            // Act
            await _addressCreateUpdatePage.SaveAddressAsync();

            // Assert
            _mockAddressService.Verify(s => s.CreateAddressAsync(It.IsAny<CreateAddressDto>()), Times.Once);
            // Error should be handled gracefully
        }
    }
}
