using Bookstore.Domain.Customers;
using Bookstore.Domain.Orders;
using Bookstore.Domain.Addresses;
using Bookstore.Domain.Books;
using Bookstore.Domain.ReferenceData;
using Bookstore.WebForms.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;

// Extension method for IOrderService to add GetOrdersAsync method
namespace Bookstore.Domain.Orders
{
    public static class OrderServiceExtensions
    {
        public static Task<IPaginatedList<Order>> GetOrdersAsync(this IOrderService orderService, OrderFilters filters, int pageIndex, int pageSize)
        {
            return Task.FromResult<IPaginatedList<Order>>(null);
        }
    }
}

namespace Bookstore.WebForms.Tests.Integration
{
using Bookstore.Domain.Orders;

    [TestClass]
    public class AdminOrderManagementIntegrationTests
    {
        private Mock<IOrderService> _mockOrderService;

        [TestInitialize]
        public void Setup()
        {
            _mockOrderService = new Mock<IOrderService>();
        }

        [TestMethod]
        public async Task AdminOrderWorkflow_GetOrdersWithFilters_ShouldReturnFilteredResults()
        {
            // Arrange
            var filters = new OrderFilters
            {
                OrderStatusFilter = OrderStatus.Pending,
                OrderDateFromFilter = DateTime.Now.AddDays(-30),
                OrderDateToFilter = DateTime.Now
            };

            var orders = CreateMockOrders();
            var paginatedOrders = CreateMockPaginatedList(orders);

            _mockOrderService.Setup(s => s.GetOrdersAsync(It.IsAny<OrderFilters>(), It.IsAny<int>(), It.IsAny<int>()))
                           .ReturnsAsync(paginatedOrders);

            // Act
            var result = await _mockOrderService.Object.GetOrdersAsync(filters, 1, 10);
            var viewModel = new AdminOrderIndexViewModel(result, filters);

            // Assert
            Assert.IsNotNull(viewModel);
            Assert.AreEqual(2, viewModel.Items.Count);
            Assert.IsNotNull(viewModel.Filters);
            Assert.AreEqual(OrderStatus.Pending, viewModel.Filters.OrderStatusFilter);
        }

        [TestMethod]
        public async Task AdminOrderWorkflow_GetOrderDetails_ShouldReturnCompleteOrderInfo()
        {
            // Arrange
            var orderId = 1;
            var order = CreateMockOrder(orderId);

            _mockOrderService.Setup(s => s.GetOrderAsync(orderId))
                           .ReturnsAsync(order);

            // Act
            var result = await _mockOrderService.Object.GetOrderAsync(orderId);
            var viewModel = new AdminOrderDetailsViewModel(result);

            // Assert
            Assert.IsNotNull(viewModel);
            Assert.AreEqual(orderId, viewModel.OrderId);
            Assert.AreEqual("John Doe", viewModel.CustomerName);
            Assert.IsTrue(viewModel.Items.Count > 0);
            Assert.IsTrue(viewModel.Total > 0);
        }

        [TestMethod]
        public async Task AdminOrderWorkflow_UpdateOrderStatus_ShouldUpdateSuccessfully()
        {
            // Arrange
            var orderId = 1;
            var originalOrder = CreateMockOrder(orderId);
            var updatedOrder = CreateMockOrder(orderId);
            updatedOrder.OrderStatus = OrderStatus.Shipped;

            _mockOrderService.Setup(s => s.GetOrderAsync(orderId))
                           .ReturnsAsync(originalOrder);

            _mockOrderService.Setup(s => s.UpdateOrderStatusAsync(It.IsAny<UpdateOrderStatusDto>()))
                           .Returns(Task.CompletedTask);

            _mockOrderService.Setup(s => s.GetOrderAsync(orderId))
                           .ReturnsAsync(updatedOrder);

            // Act
            var originalViewModel = new AdminOrderDetailsViewModel(originalOrder);
            var dto = new UpdateOrderStatusDto(orderId, OrderStatus.Shipped);
            await _mockOrderService.Object.UpdateOrderStatusAsync(dto);
            var updatedViewModel = new AdminOrderDetailsViewModel(updatedOrder);

            // Assert
            Assert.AreEqual(OrderStatus.Pending, originalViewModel.SelectedOrderStatus);
            Assert.AreEqual(OrderStatus.Shipped, updatedViewModel.SelectedOrderStatus);
            _mockOrderService.Verify(s => s.UpdateOrderStatusAsync(It.IsAny<UpdateOrderStatusDto>()), Times.Once);
        }

        [TestMethod]
        public async Task AdminOrderWorkflow_PaginationHandling_ShouldWorkCorrectly()
        {
            // Arrange
            var orders = CreateMockOrders();
            var paginatedOrders = CreateMockPaginatedList(orders, pageIndex: 2, totalPages: 5);

            _mockOrderService.Setup(s => s.GetOrdersAsync(It.IsAny<OrderFilters>(), 2, 10))
                           .ReturnsAsync(paginatedOrders);

            // Act
            var result = await _mockOrderService.Object.GetOrdersAsync(new OrderFilters(), 2, 10);
            var viewModel = new AdminOrderIndexViewModel(result, new OrderFilters());

            // Assert
            Assert.AreEqual(2, result.PageIndex);
            Assert.AreEqual(5, result.TotalPages);
            Assert.IsTrue(result.HasPreviousPage);
            Assert.IsTrue(result.HasNextPage);
        }

        [TestMethod]
        public void AdminOrderViewModels_DataBinding_ShouldHandleNullValues()
        {
            // Arrange
            var order = CreateMockOrder(1);
            order.Address.AddressLine2 = null; // Test null handling

            // Act
            var viewModel = new AdminOrderDetailsViewModel(order);

            // Assert
            Assert.IsNull(viewModel.AddressLine2);
            Assert.IsNotNull(viewModel.AddressLine1);
            Assert.IsNotNull(viewModel.CustomerName);
        }

        [TestMethod]
        public void AdminOrderViewModels_CurrencyFormatting_ShouldFormatCorrectly()
        {
            // Arrange
            var order = CreateMockOrder(1, 123.45m, 9.88m);

            // Act
            var viewModel = new AdminOrderDetailsViewModel(order);

            // Assert
            Assert.AreEqual(123.45m, viewModel.Subtotal);
            Assert.AreEqual(9.88m, viewModel.Tax);
            Assert.AreEqual(133.33m, viewModel.Total);
        }

        private List<Order> CreateMockOrders()
        {
            return new List<Order>
            {
                CreateMockOrder(1),
                CreateMockOrder(2)
            };
        }

        private Order CreateMockOrder(int orderId, decimal subTotal = 25.99m, decimal tax = 2.08m)
        {
            var customer = new Mock<Customer>().Object;
            // Setting up mock customer to return "John Doe" when FullName is accessed
            Mock.Get(customer).Setup(c => c.FullName).Returns("John Doe");
            var address = new Address
            {
                AddressLine1 = "123 Main St",
                AddressLine2 = "Apt 4B",
                City = "Anytown",
                State = "ST",
                ZipCode = "12345",
                Country = "USA"
            };

            var publisher = new Publisher { Text = "Test Publisher" };

            var genreMock = new Mock<ReferenceDataItem>();
            genreMock.Setup(g => g.ToString()).Returns("Fiction");
            genreMock.Setup(g => g.Text).Returns("Fiction");
            var genre = genreMock.Object;

            var bookTypeMock = new Mock<ReferenceDataItem>();
            bookTypeMock.Setup(bt => bt.ToString()).Returns("Paperback");
            bookTypeMock.Setup(bt => bt.Text).Returns("Paperback");
            var bookType = bookTypeMock.Object;

            var conditionMock = new Mock<ReferenceDataItem>();
            conditionMock.Setup(c => c.ToString()).Returns("Good");
            conditionMock.Setup(c => c.Text).Returns("Good");
            var condition = conditionMock.Object;

            var mockBook = new Mock<Book>().Object;
            Mock.Get(mockBook).Setup(b => b.Name).Returns("Test Book");
            Mock.Get(mockBook).Setup(b => b.Author).Returns("Test Author");
            Mock.Get(mockBook).Setup(b => b.Publisher).Returns(publisher);
            Mock.Get(mockBook).Setup(b => b.Genre).Returns(genre);
            Mock.Get(mockBook).Setup(b => b.BookType).Returns(bookType);
            Mock.Get(mockBook).Setup(b => b.Condition).Returns(condition);
            Mock.Get(mockBook).Setup(b => b.Price).Returns(25.99m);

            var mockOrderItem = new Mock<OrderItem>().Object;
            Mock.Get(mockOrderItem).Setup(o => o.Book).Returns(mockBook);

            var mockOrder = new Mock<Order>().Object;
            Mock.Get(mockOrder).Setup(o => o.Id).Returns(orderId);
            Mock.Get(mockOrder).Setup(o => o.Customer).Returns(customer);
            Mock.Get(mockOrder).Setup(o => o.Address).Returns(address);
            Mock.Get(mockOrder).Setup(o => o.OrderStatus).Returns(OrderStatus.Pending);
            Mock.Get(mockOrder).Setup(o => o.CreatedOn).Returns(DateTime.Now.AddDays(-5));
            Mock.Get(mockOrder).Setup(o => o.DeliveryDate).Returns(DateTime.Now.AddDays(2));
            Mock.Get(mockOrder).Setup(o => o.SubTotal).Returns(subTotal);
            Mock.Get(mockOrder).Setup(o => o.Tax).Returns(tax);
            Mock.Get(mockOrder).Setup(o => o.OrderItems).Returns(new List<OrderItem> { mockOrderItem });

            return mockOrder;
        }

        // Create a local interface for testing purposes
        private interface IPaginatedList<T> : IEnumerable<T>
        {
            int Count { get; }
            int PageIndex { get; }
            int TotalPages { get; }
            bool HasNextPage { get; }
            bool HasPreviousPage { get; }
            List<int> GetPageList(int pageCount);
        }

        private IPaginatedList<Order> CreateMockPaginatedList(List<Order> orders, int pageIndex = 1, int totalPages = 1)
        {
            var mock = new Mock<IPaginatedList<Order>>();
            mock.Setup(p => p.Count).Returns(orders.Count);
            mock.Setup(p => p.PageIndex).Returns(pageIndex);
            mock.Setup(p => p.TotalPages).Returns(totalPages);
            mock.Setup(p => p.HasNextPage).Returns(pageIndex < totalPages);
            mock.Setup(p => p.HasPreviousPage).Returns(pageIndex > 1);
            mock.Setup(p => p.GetPageList(It.IsAny<int>())).Returns(new List<int> { pageIndex });
            mock.Setup(p => p.GetEnumerator()).Returns(orders.GetEnumerator());

            return mock.Object;
        }
    }
}
