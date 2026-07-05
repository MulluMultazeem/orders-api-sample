using Microsoft.AspNetCore.Mvc;

namespace OrderService.Api.Controllers
{
    /// <summary>
    /// Handles order lifecycle operations. Kept intentionally thin — all
    /// business logic lives in IOrderService so this class stays testable
    /// and easy to reason about at a glance.
    /// </summary>
    [ApiController]
    [Route("api/v2/orders")]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(IOrderService orderService, ILogger<OrdersController> logger)
        {
            _orderService = orderService;
            _logger = logger;
        }

        /// <summary>
        /// Retrieves a single order by id.
        /// </summary>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<OrderResponse>> GetById(Guid id, CancellationToken ct)
        {
            var order = await _orderService.GetByIdAsync(id, ct);
            if (order is null)
            {
                return NotFound(new { message = $"Order '{id}' was not found." });
            }

            return Ok(order);
        }

        /// <summary>
        /// Creates a new order. Validation is enforced via data annotations
        /// on the request DTO plus domain-level checks in the service layer
        /// (e.g. stock availability), so the controller doesn't need to know
        /// about either.
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<OrderResponse>> Create(
            [FromBody] CreateOrderRequest request, CancellationToken ct)
        {
            try
            {
                var created = await _orderService.CreateAsync(request, ct);
                return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
            }
            catch (DomainValidationException ex)
            {
                // Domain rules (e.g. "insufficient stock") are distinct from
                // model-binding validation — surfaced as 400 with a clear
                // reason rather than leaking an exception message.
                _logger.LogWarning(ex, "Order creation rejected for client {ClientId}", request.ClientId);
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Updates the sync status of an order (used by client sync jobs).
        /// PATCH rather than PUT since callers only ever change one field.
        /// </summary>
        [HttpPatch("{id:guid}/status")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateStatus(
            Guid id, [FromBody] UpdateOrderStatusRequest request, CancellationToken ct)
        {
            var updated = await _orderService.UpdateStatusAsync(id, request.NewStatus, ct);
            if (!updated)
            {
                return NotFound();
            }

            return NoContent();
        }
    }
}
