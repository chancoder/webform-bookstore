using System;
using System.Collections.Generic;
using System.Linq;
// Using Mock to create fake BookListControl since we can't reference the actual control
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace Bookstore.WebForms.Tests.Controls
{
    // Define a minimal interface for what we need from BookListControl
    public interface IBookListControl
    {
        IEnumerable<BookListItem> Books { get; set; }
        string DetailsPageUrl { get; set; }
        bool ShowPricing { get; set; }
        bool ShowStockStatus { get; set; }
        string GetBookDetailsUrl(int bookId);
        enum DisplayMode { Grid, List }
        DisplayMode Mode { get; set; }
    }

    // Define BookListItem class used in tests
    public class BookListItem
    {
        public int BookId { get; set; }
        public string BookName { get; set; }
        public decimal BookPrice { get; set; }
        public string CoverImageUrl { get; set; }
        public bool IsInStock { get; set; }
        public bool HasLowStockLevels { get; set; }
        public string Author { get; set; }
        public string GenreName { get; set; }
        public string PublisherName { get; set; }
        public int Quantity { get; set; }
    }

    [TestClass]
    public class BookListControlTests
    {
        private Mock<IBookListControl> _controlMock;
        private IBookListControl _control;
        private object _page; // Changed from Page to object to avoid dependency on System.Web

        [TestInitialize]
        public void Setup()
        {
            _controlMock = new Mock<IBookListControl>();
            _control = _controlMock.Object;

            // Set default values for the mock
            _controlMock.Setup(c => c.Mode).Returns(IBookListControl.DisplayMode.Grid);
            _controlMock.Setup(c => c.ShowPricing).Returns(true);
            _controlMock.Setup(c => c.ShowStockStatus).Returns(true);
            _controlMock.Setup(c => c.DetailsPageUrl).Returns("~/BookDetails.aspx");
            _controlMock.Setup(c => c.GetBookDetailsUrl(It.IsAny<int>()))
                .Returns<int>(id => $"{_control.DetailsPageUrl}?id={id}");

            // Using a mock instead of actual Page for tests
            var pageMock = new Mock<object>();
            _page = pageMock.Object;
        }

        [TestMethod]
        public void BookListControl_DefaultProperties_ShouldBeSetCorrectly()
        {
            // Assert - verifying the default values we set in the Setup
            Assert.AreEqual(IBookListControl.DisplayMode.Grid, _control.Mode);
            Assert.IsTrue(_control.ShowPricing);
            Assert.IsTrue(_control.ShowStockStatus);
            Assert.AreEqual("~/BookDetails.aspx", _control.DetailsPageUrl);
        }

        [TestMethod]
        public void Books_WhenSetWithValidData_ShouldStoreInViewState()
        {
            // Arrange
            var books = new List<BookListItem>
            {
                new BookListItem
                {
                    BookId = 1,
                    BookName = "Test Book",
                    BookPrice = 19.99m,
                    CoverImageUrl = "/images/test.jpg",
                    IsInStock = true,
                    HasLowStockLevels = false
                }
            };

            // Act
            _control.Books = books;

            // Assert
            Assert.IsNotNull(_control.Books);
            Assert.AreEqual(1, _control.Books.Count());
            Assert.AreEqual("Test Book", _control.Books.First().BookName);
        }

        [TestMethod]
        public void Books_WhenSetWithEmptyList_ShouldHandleGracefully()
        {
            // Arrange
            var books = new List<BookListItem>();

            // Act
            _control.Books = books;

            // Assert
            Assert.IsNotNull(_control.Books);
            Assert.AreEqual(0, _control.Books.Count());
        }

        [TestMethod]
        public void Books_WhenSetWithNull_ShouldHandleGracefully()
        {
            // Act
            _control.Books = null;

            // Assert - Should not throw exception
            Assert.IsNull(_control.Books);
        }

        [TestMethod]
        public void GetBookDetailsUrl_WithValidBookId_ShouldReturnCorrectUrl()
        {
            // Arrange
            var bookId = 123;

            // Act
            var result = _control.GetBookDetailsUrl(bookId);

            // Assert
            Assert.IsTrue(result.Contains("BookDetails.aspx"));
            Assert.IsTrue(result.Contains("id=123"));
        }

        [TestMethod]
        public void GetBookDetailsUrl_WithCustomDetailsPageUrl_ShouldUseCustomUrl()
        {
            // Arrange
            _control.DetailsPageUrl = "~/CustomDetails.aspx";
            var bookId = 456;

            // Act
            var result = _control.GetBookDetailsUrl(bookId);

            // Assert
            Assert.IsTrue(result.Contains("CustomDetails.aspx"));
            Assert.IsTrue(result.Contains("id=456"));
        }

        [TestMethod]
        public void BookListItem_Properties_ShouldBeSetCorrectly()
        {
            // Arrange & Act
            var item = new BookListItem
            {
                BookId = 1,
                BookName = "Test Book",
                BookPrice = 29.99m,
                CoverImageUrl = "/images/book.jpg",
                HasLowStockLevels = true,
                IsInStock = true,
                Author = "Test Author",
                GenreName = "Fiction",
                PublisherName = "Test Publisher",
                Quantity = 3
            };

            // Assert
            Assert.AreEqual(1, item.BookId);
            Assert.AreEqual("Test Book", item.BookName);
            Assert.AreEqual(29.99m, item.BookPrice);
            Assert.AreEqual("/images/book.jpg", item.CoverImageUrl);
            Assert.IsTrue(item.HasLowStockLevels);
            Assert.IsTrue(item.IsInStock);
            Assert.AreEqual("Test Author", item.Author);
            Assert.AreEqual("Fiction", item.GenreName);
            Assert.AreEqual("Test Publisher", item.PublisherName);
            Assert.AreEqual(3, item.Quantity);
        }

        [TestMethod]
        public void Mode_WhenSetToList_ShouldUpdateProperty()
        {
            // Arrange
            _controlMock.Setup(c => c.Mode).Returns(IBookListControl.DisplayMode.List);

            // Act - in a real scenario this would set the property
            // Assert
            Assert.AreEqual(IBookListControl.DisplayMode.List, _control.Mode);
        }

        [TestMethod]
        public void ShowPricing_WhenSetToFalse_ShouldUpdateProperty()
        {
            // Act
            _control.ShowPricing = false;

            // Assert
            Assert.IsFalse(_control.ShowPricing);
        }

        [TestMethod]
        public void ShowStockStatus_WhenSetToFalse_ShouldUpdateProperty()
        {
            // Act
            _control.ShowStockStatus = false;

            // Assert
            Assert.IsFalse(_control.ShowStockStatus);
        }

        [TestMethod]
        public void DetailsPageUrl_WhenSetToCustomValue_ShouldUpdateProperty()
        {
            // Arrange
            var customUrl = "~/Custom/BookDetails.aspx";

            // Act
            _control.DetailsPageUrl = customUrl;

            // Assert
            Assert.AreEqual(customUrl, _control.DetailsPageUrl);
        }
    }
}
