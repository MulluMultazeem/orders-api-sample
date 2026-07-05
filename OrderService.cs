namespace OrderService.Api.Services
{
    public interface IOrderService
    {
        Task<OrderResponse?> GetByIdAsync(Guid id, CancellationToken ct);
        Task<OrderResponse> CreateAsync(CreateOrderRequest request, CancellationToken ct);
        Task<bool> UpdateStatusAsync(Guid id, OrderStatus newStatus, CancellationToken ct);
    }

    /// <summary>
    /// Owns order business rules. Depends only on IOrderRepository (not on
    /// EF Core directly), which is what makes this class unit-testable
    /// without a database.
    /// </summary>
    public class OrderService : IOrderService
    {
        private readonly IOrderRepository _repository;
        private readonly IStockChecker _stockChecker;

        public OrderService(IOrderRepository repository, IStockChecker stockChecker)
        {
            _repository = repository;
            _stockChecker = stockChecker;
        }

        public async Task<OrderResponse?> GetByIdAsync(Guid id, CancellationToken ct)
        {
            var order = await _repository.GetByIdAsync(id, ct);
            return order is null ? null : OrderResponse.FromEntity(order);
        }

        public async Task<OrderResponse> CreateAsync(CreateOrderRequest request, CancellationToken ct)
        {
            // Domain rule: don't accept an order we can't fulfill. This lives
            // here rather than in the controller so any future caller
            // (a background job, a gRPC endpoint) gets the same guarantee.
            var hasStock = await _stockChecker.HasSufficientStockAsync(request.Items, ct);
            if (!hasStock)
            {
                throw new DomainValidationException(
                    "One or more items in this order are out of stock.");
            }

            var order = new Order
            {
                Id = Guid.NewGuid(),
                ClientId = request.ClientId,
                Items = request.Items.Select(i => new OrderItem
                {
                    Sku = i.Sku,
                    Quantity = i.Quantity
                }).ToList(),
                Status = OrderStatus.Pending,
                CreatedAtUtc = DateTime.UtcNow
            };

            await _repository.AddAsync(order, ct);
            return OrderResponse.FromEntity(order);
        }

        public async Task<bool> UpdateStatusAsync(Guid id, OrderStatus newStatus, CancellationToken ct)
        {
            var order = await _repository.GetByIdAsync(id, ct);
            if (order is null)
            {
                return false;
            }

            order.Status = newStatus;
            order.UpdatedAtUtc = DateTime.UtcNow;
            await _repository.UpdateAsync(order, ct);
            return true;
        }
    }

    public class DomainValidationException : Exception
    {
        public DomainValidationException(string message) : base(message) { }
    }
}
