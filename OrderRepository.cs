using Microsoft.EntityFrameworkCore;

namespace OrderService.Api.Data
{
    public interface IOrderRepository
    {
        Task<Order?> GetByIdAsync(Guid id, CancellationToken ct);
        Task AddAsync(Order order, CancellationToken ct);
        Task UpdateAsync(Order order, CancellationToken ct);
    }

    /// <summary>
    /// Thin EF Core wrapper. No business logic here on purpose — this class
    /// only knows how to talk to the database, so it stays trivial to reason
    /// about and doesn't need to be mocked in service-layer unit tests
    /// (IOrderRepository is mocked instead).
    /// </summary>
    public class OrderRepository : IOrderRepository
    {
        private readonly AppDbContext _db;

        public OrderRepository(AppDbContext db)
        {
            _db = db;
        }

        public async Task<Order?> GetByIdAsync(Guid id, CancellationToken ct)
        {
            return await _db.Orders
                .Include(o => o.Items)
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == id, ct);
        }

        public async Task AddAsync(Order order, CancellationToken ct)
        {
            _db.Orders.Add(order);
            await _db.SaveChangesAsync(ct);
        }

        public async Task UpdateAsync(Order order, CancellationToken ct)
        {
            _db.Orders.Update(order);
            await _db.SaveChangesAsync(ct);
        }
    }
}
