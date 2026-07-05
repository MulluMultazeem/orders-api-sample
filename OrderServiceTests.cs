using Moq;
using Xunit;
using OrderService.Api.Services;
using OrderService.Api.Data;

namespace OrderService.Api.Tests
{
    /// <summary>
    /// Because OrderService depends only on interfaces (IOrderRepository,
    /// IStockChecker), every test here runs with zero database and zero
    /// network calls — fast, deterministic, and focused purely on business
    /// logic. This is the same pattern that got us to 80% coverage in
    /// production without tests becoming a maintenance burden.
    /// </summary>
    public class OrderServiceTests
    {
        private readonly Mock<IOrderRepository> _repositoryMock = new();
        private readonly Mock<IStockChecker> _stockCheckerMock = new();
        private readonly OrderService _sut; // "system under test"

        public OrderServiceTests()
        {
            _sut = new OrderService(_repositoryMock.Object, _stockCheckerMock.Object);
        }

        [Fact]
        public async Task CreateAsync_WithSufficientStock_CreatesAndReturnsOrder()
        {
            // Arrange
            _stockCheckerMock
                .Setup(s => s.HasSufficientStockAsync(It.IsAny<List<OrderItemRequest>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            var request = new CreateOrderRequest
            {
                ClientId = "client-123",
                Items = new List<OrderItemRequest> { new() { Sku = "SKU-1", Quantity = 2 } }
            };

            // Act
            var result = await _sut.CreateAsync(request, CancellationToken.None);

            // Assert
            Assert.Equal("client-123", result.ClientId);
            Assert.Equal("Pending", result.Status);
            _repositoryMock.Verify(r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreateAsync_WithInsufficientStock_ThrowsDomainValidationException()
        {
            // Arrange
            _stockCheckerMock
                .Setup(s => s.HasSufficientStockAsync(It.IsAny<List<OrderItemRequest>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            var request = new CreateOrderRequest
            {
                ClientId = "client-123",
                Items = new List<OrderItemRequest> { new() { Sku = "OUT-OF-STOCK", Quantity = 5 } }
            };

            // Act + Assert
            await Assert.ThrowsAsync<DomainValidationException>(
                () => _sut.CreateAsync(request, CancellationToken.None));

            // Confirm we never touch the repository if the domain rule fails —
            // this is the kind of behavioral assertion that catches bugs
            // a pure "did it throw" test would miss.
            _repositoryMock.Verify(r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetByIdAsync_WhenOrderDoesNotExist_ReturnsNull()
        {
            // Arrange
            _repositoryMock
                .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Order?)null);

            // Act
            var result = await _sut.GetByIdAsync(Guid.NewGuid(), CancellationToken.None);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task UpdateStatusAsync_WhenOrderExists_UpdatesStatusAndReturnsTrue()
        {
            // Arrange
            var existingOrder = new Order { Id = Guid.NewGuid(), Status = OrderStatus.Pending };
            _repositoryMock
                .Setup(r => r.GetByIdAsync(existingOrder.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingOrder);

            // Act
            var result = await _sut.UpdateStatusAsync(existingOrder.Id, OrderStatus.Synced, CancellationToken.None);

            // Assert
            Assert.True(result);
            Assert.Equal(OrderStatus.Synced, existingOrder.Status);
            _repositoryMock.Verify(r => r.UpdateAsync(existingOrder, It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
