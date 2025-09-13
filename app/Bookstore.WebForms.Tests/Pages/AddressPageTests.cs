using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Bookstore.Domain.Addresses;
using Bookstore.WebForms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using System.Text;
using System.Reflection;

namespace Bookstore.WebForms.Tests.Pages
{
    [TestClass]
    public class AddressPageTests
    {
        private Mock<IAddressService> _mockAddressService;
        private Address _addressPage;
        private Mock<Microsoft.AspNetCore.Http.HttpContext> _mockHttpContext;
        private Mock<HttpRequest> _mockRequest;
        private Mock<HttpResponse> _mockResponse;

        [TestInitialize]
        public void Setup()
        {
            _mockAddressService = new Mock<IAddressService>();
            _addressPage = Mock.Of<Address>();
            _addressPage.AddressService = _mockAddressService.Object;

            // Setup mock HTTP context
            _mockHttpContext = new Mock<Microsoft.AspNetCore.Http.HttpContext>();
            _mockRequest = new Mock<HttpRequest>();
            _mockResponse = new Mock<HttpResponse>();

            _mockHttpContext.Setup(c => c.Request).Returns(_mockRequest.Object);
            _mockHttpContext.Setup(c => c.Response).Returns(_mockResponse.Object);

            // Setup authenticated user
            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "test-user-123")
            }, "test");
            var principal = new ClaimsPrincipal(identity);
            _mockHttpContext.Setup(c => c.User).Returns(principal);
        }

        [TestMethod]
        public async Task LoadAddressesAsync_WithValidUser_LoadsAddressesSuccessfully()
        {
            // Arrange
            var address1 = Mock.Of<Domain.Addresses.Address>();
            address1.Id = 1;
            address1.AddressLine1 = "123 Main St";
            address1.City = "Anytown";
            address1.State = "CA";
            address1.Country = "USA";
            address1.ZipCode = "12345";

            var address2 = Mock.Of<Domain.Addresses.Address>();
            address2.Id = 2;
            address2.AddressLine1 = "456 Oak Ave";
            address2.City = "Another City";
            address2.State = "NY";
            address2.Country = "USA";
            address2.ZipCode = "67890";

            var addresses = new List<Domain.Addresses.Address>
            {
                address1,
                address2
            };

            _mockAddressService.Setup(s => s.GetAddressesAsync("test-user-123"))
                .ReturnsAsync(addresses);

            // Act
            await _addressPage.LoadAddressesAsync();

            // Assert
            _mockAddressService.Verify(s => s.GetAddressesAsync("test-user-123"), Times.Once);
        }

        [TestMethod]
        public async Task DeleteAddressAsync_WithValidAddress_DeletesAddressSuccessfully()
        {
            // Arrange
            int addressId = 123;
            _mockAddressService.Setup(s => s.DeleteAddressAsync(It.IsAny<DeleteAddressDto>()))
                .Returns(Task.CompletedTask);

            // Act - Use reflection to call the private/non-public method
            var methodInfo = typeof(Address).GetMethod("DeleteAddressAsync",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            await (Task)methodInfo.Invoke(_addressPage, new object[] { addressId });

            // Assert
            _mockAddressService.Verify(s => s.DeleteAddressAsync(It.Is<DeleteAddressDto>(dto =>
                dto.AddressId == addressId)), Times.Once);
        }

        [TestMethod]
        public async Task DeleteAddressAsync_WithServiceException_HandlesErrorGracefully()
        {
            // Arrange
            int addressId = 123;
            _mockAddressService.Setup(s => s.DeleteAddressAsync(It.IsAny<DeleteAddressDto>()))
                .ThrowsAsync(new Exception("Service error"));

            // Act - Use reflection to call the private/non-public method
            var methodInfo = typeof(Address).GetMethod("DeleteAddressAsync",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            await (Task)methodInfo.Invoke(_addressPage, new object[] { addressId });

            // Assert
            _mockAddressService.Verify(s => s.DeleteAddressAsync(It.IsAny<DeleteAddressDto>()), Times.Once);
            // Error should be handled gracefully
        }
    }
}
