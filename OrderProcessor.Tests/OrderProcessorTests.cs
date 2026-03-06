using System;
using Xunit;
using Moq;
using FluentAssertions;
using OrderProcessor.Core.Interfaces;
using OrderProcessor.Core.Models;

namespace OrderProcessor.Tests
{
    public class OrderProcessorTests
    {
        private readonly Mock<IDatabase> _mockDatabase;
        private readonly Mock<IEmailService> _mockEmailService;
        private readonly Core.Services.OrderProcessor _sut;

        public OrderProcessorTests()
        {
            _mockDatabase = new Mock<IDatabase>();
            _mockEmailService = new Mock<IEmailService>();
            _sut = new Core.Services.OrderProcessor(_mockDatabase.Object, _mockEmailService.Object);
        }

        [Fact]
        public void ProcessOrder_WithNullOrder_ThrowsArgumentNullException()
        {
            Order nullOrder = null;

            Action act = () => _sut.ProcessOrder(nullOrder);

            act.Should().Throw<ArgumentNullException>()
                .WithParameterName("order");
        }

        [Fact]
        public void ProcessOrder_WithZeroTotalAmount_ReturnsFalseAndDoesNotProcess()
        {
            var order = new Order
            {
                Id = 1,
                CustomerEmail = "test@example.com",
                TotalAmount = 0,
                IsProcessed = false
            };

            var result = _sut.ProcessOrder(order);

            result.Should().BeFalse();
            order.IsProcessed.Should().BeFalse();
            _mockDatabase.Verify(x => x.Save(It.IsAny<Order>()), Times.Never);
            _mockEmailService.Verify(x => x.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void ProcessOrder_WithNegativeTotalAmount_ReturnsFalseAndDoesNotProcess()
        {
            var order = new Order
            {
                Id = 1,
                CustomerEmail = "test@example.com",
                TotalAmount = -50,
                IsProcessed = false
            };

            var result = _sut.ProcessOrder(order);

            result.Should().BeFalse();
            order.IsProcessed.Should().BeFalse();
            _mockDatabase.Verify(x => x.Save(It.IsAny<Order>()), Times.Never);
            _mockEmailService.Verify(x => x.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void ProcessOrder_WhenDatabaseIsNotConnected_CallsConnectBeforeSave()
        {
            var order = new Order
            {
                Id = 1,
                CustomerEmail = "test@example.com",
                TotalAmount = 50,
                IsProcessed = false
            };

            _mockDatabase.Setup(x => x.IsConnected).Returns(false);
            _mockDatabase.Setup(x => x.Connect()).Verifiable();

            var result = _sut.ProcessOrder(order);

            _mockDatabase.Verify(x => x.Connect(), Times.Once);
            _mockDatabase.Verify(x => x.Save(order), Times.Once);
            result.Should().BeTrue();
        }

        [Fact]
        public void ProcessOrder_WhenDatabaseIsConnected_DoesNotCallConnect()
        {
            var order = new Order
            {
                Id = 1,
                CustomerEmail = "test@example.com",
                TotalAmount = 50,
                IsProcessed = false
            };

            _mockDatabase.Setup(x => x.IsConnected).Returns(true);

            var result = _sut.ProcessOrder(order);

            _mockDatabase.Verify(x => x.Connect(), Times.Never);
            _mockDatabase.Verify(x => x.Save(order), Times.Once);
            result.Should().BeTrue();
        }

        [Fact]
        public void ProcessOrder_WithTotalAmountLessThanOrEqualTo100_DoesNotSendEmailAndSetsIsProcessedFalse()
        {
            var order = new Order
            {
                Id = 1,
                CustomerEmail = "test@example.com",
                TotalAmount = 50,
                IsProcessed = false
            };

            _mockDatabase.Setup(x => x.IsConnected).Returns(true);

            var result = _sut.ProcessOrder(order);

            result.Should().BeTrue();
            order.IsProcessed.Should().BeFalse();
            _mockEmailService.Verify(x => x.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void ProcessOrder_WithTotalAmountGreaterThan100_SendsEmailAndSetsIsProcessedTrue()
        {
            var order = new Order
            {
                Id = 1,
                CustomerEmail = "test@example.com",
                TotalAmount = 150,
                IsProcessed = false
            };

            _mockDatabase.Setup(x => x.IsConnected).Returns(true);

            var result = _sut.ProcessOrder(order);

            result.Should().BeTrue();
            order.IsProcessed.Should().BeTrue();
            _mockEmailService.Verify(x => x.SendOrderConfirmation(order.CustomerEmail, order.Id), Times.Once);
        }

        [Fact]
        public void ProcessOrder_WithTotalAmountExactly100_DoesNotSendEmailAndSetsIsProcessedFalse()
        {
            var order = new Order
            {
                Id = 1,
                CustomerEmail = "test@example.com",
                TotalAmount = 100,
                IsProcessed = false
            };

            _mockDatabase.Setup(x => x.IsConnected).Returns(true);

            var result = _sut.ProcessOrder(order);

            result.Should().BeTrue();
            order.IsProcessed.Should().BeFalse();
            _mockEmailService.Verify(x => x.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void ProcessOrder_WhenDatabaseSaveThrowsException_ReturnsFalse()
        {
            var order = new Order
            {
                Id = 1,
                CustomerEmail = "test@example.com",
                TotalAmount = 50,
                IsProcessed = false
            };

            _mockDatabase.Setup(x => x.IsConnected).Returns(true);
            _mockDatabase.Setup(x => x.Save(It.IsAny<Order>())).Throws(new Exception("Database error"));

            var result = _sut.ProcessOrder(order);

            result.Should().BeFalse();
            _mockEmailService.Verify(x => x.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void ProcessOrder_WhenDatabaseConnectionThrowsException_ReturnsFalse()
        {
            var order = new Order
            {
                Id = 1,
                CustomerEmail = "test@example.com",
                TotalAmount = 50,
                IsProcessed = false
            };

            _mockDatabase.Setup(x => x.IsConnected).Returns(false);
            _mockDatabase.Setup(x => x.Connect()).Throws(new Exception("Connection failed"));

            var result = _sut.ProcessOrder(order);

            result.Should().BeFalse();
            _mockDatabase.Verify(x => x.Save(It.IsAny<Order>()), Times.Never);
        }

        [Fact]
        public void ProcessOrder_WithHighValueOrder_SavesOrderBeforeSendingEmail()
        {
            var order = new Order
            {
                Id = 1,
                CustomerEmail = "test@example.com",
                TotalAmount = 200,
                IsProcessed = false
            };

            _mockDatabase.Setup(x => x.IsConnected).Returns(true);

            var callOrder = new System.Collections.Generic.List<string>();

            _mockDatabase.Setup(x => x.Save(It.IsAny<Order>()))
                .Callback(() => callOrder.Add("Save"));

            _mockEmailService.Setup(x => x.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()))
                .Callback(() => callOrder.Add("SendEmail"));

            var result = _sut.ProcessOrder(order);

            result.Should().BeTrue();
            callOrder.Should().Equal("Save", "SendEmail");
        }
    }
}