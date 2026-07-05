using System.ComponentModel.DataAnnotations;

namespace OrderService.Api
{
    // ---- Domain model ----

    public enum OrderStatus { Pending, Synced, Cancelled }

    public class Order
    {
        public Guid Id { get; set; }
        public string ClientId { get; set; } = default!;
        public List<OrderItem> Items { get; set; } = new();
        public OrderStatus Status { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
    }

    public class OrderItem
    {
        public string Sku { get; set; } = default!;
        public int Quantity { get; set; }
    }

    // ---- Request DTOs (never expose the domain model directly on the wire) ----

    public class CreateOrderRequest
    {
        [Required]
        public string ClientId { get; set; } = default!;

        [Required, MinLength(1, ErrorMessage = "An order must contain at least one item.")]
        public List<OrderItemRequest> Items { get; set; } = new();
    }

    public class OrderItemRequest
    {
        [Required]
        public string Sku { get; set; } = default!;

        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1.")]
        public int Quantity { get; set; }
    }

    public class UpdateOrderStatusRequest
    {
        [Required]
        public OrderStatus NewStatus { get; set; }
    }

    // ---- Response DTOs ----

    public class OrderResponse
    {
        public Guid Id { get; set; }
        public string ClientId { get; set; } = default!;
        public List<OrderItemRequest> Items { get; set; } = new();
        public string Status { get; set; } = default!;
        public DateTime CreatedAtUtc { get; set; }

        public static OrderResponse FromEntity(Order order) => new()
        {
            Id = order.Id,
            ClientId = order.ClientId,
            Items = order.Items.Select(i => new OrderItemRequest
            {
                Sku = i.Sku,
                Quantity = i.Quantity
            }).ToList(),
            Status = order.Status.ToString(),
            CreatedAtUtc = order.CreatedAtUtc
        };
    }
}
