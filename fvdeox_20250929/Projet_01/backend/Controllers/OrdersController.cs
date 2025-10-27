using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StockManagement.API.Data;
using StockManagement.API.Models;
using StockManagement.API.Services;

namespace StockManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly StockContext _context;
    private readonly IMessageService _messageService;

    public OrdersController(StockContext context, IMessageService messageService)
    {
        _context = context;
        _messageService = messageService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Order>>> GetOrders()
    {
        var orders = await _context.Orders
            .Include(o => o.Supplier)
            .Include(o => o.Creator)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

        return Ok(orders);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Order>> GetOrder(int id)
    {
        var order = await _context.Orders
            .Include(o => o.Supplier)
            .Include(o => o.Creator)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
        {
            return NotFound();
        }

        return Ok(order);
    }

    [HttpPost]
    public async Task<ActionResult<Order>> CreateOrder(Order order)
    {
        order.OrderNumber = GenerateOrderNumber();
        order.OrderDate = DateTime.UtcNow;
        order.CreatedAt = DateTime.UtcNow;
        order.UpdatedAt = DateTime.UtcNow;

        // Calculer le montant total
        order.TotalAmount = order.OrderItems.Sum(oi => oi.Quantity * oi.UnitPrice);

        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        await _messageService.PublishAsync("order.created", new
        {
            OrderId = order.Id,
            OrderNumber = order.OrderNumber,
            TotalAmount = order.TotalAmount,
            Status = order.Status
        });

        return CreatedAtAction(nameof(GetOrder), new { id = order.Id }, order);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateOrder(int id, Order order)
    {
        if (id != order.Id)
        {
            return BadRequest();
        }

        var existingOrder = await _context.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (existingOrder == null)
        {
            return NotFound();
        }

        existingOrder.SupplierId = order.SupplierId;
        existingOrder.Status = order.Status;
        existingOrder.DeliveryDate = order.DeliveryDate;
        existingOrder.UpdatedAt = DateTime.UtcNow;

        // Recalculer le montant total si les items ont changé
        existingOrder.TotalAmount = existingOrder.OrderItems.Sum(oi => oi.Quantity * oi.UnitPrice);

        await _context.SaveChangesAsync();

        await _messageService.PublishAsync("order.updated", new
        {
            OrderId = order.Id,
            OrderNumber = order.OrderNumber,
            Status = order.Status
        });

        return NoContent();
    }

    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] string status)
    {
        var order = await _context.Orders.FindAsync(id);
        if (order == null)
        {
            return NotFound();
        }

        var oldStatus = order.Status;
        order.Status = status;
        order.UpdatedAt = DateTime.UtcNow;

        if (status == "Delivered")
        {
            order.DeliveryDate = DateTime.UtcNow;

            // Mettre à jour le stock pour chaque produit de la commande
            var orderItems = await _context.OrderItems
                .Include(oi => oi.Product)
                .Where(oi => oi.OrderId == id)
                .ToListAsync();

            foreach (var item in orderItems)
            {
                item.Product.StockQuantity += item.Quantity;

                // Créer un mouvement de stock
                var stockMovement = new StockMovement
                {
                    ProductId = item.ProductId,
                    MovementType = "IN",
                    Quantity = item.Quantity,
                    Reference = order.OrderNumber,
                    Notes = $"Réception commande {order.OrderNumber}",
                    CreatedAt = DateTime.UtcNow
                };

                _context.StockMovements.Add(stockMovement);
            }
        }

        await _context.SaveChangesAsync();

        await _messageService.PublishAsync("order.status.changed", new
        {
            OrderId = order.Id,
            OrderNumber = order.OrderNumber,
            OldStatus = oldStatus,
            NewStatus = status,
            DeliveryDate = order.DeliveryDate
        });

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteOrder(int id)
    {
        var order = await _context.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
        {
            return NotFound();
        }

        if (order.Status == "Delivered")
        {
            return BadRequest("Cannot delete a delivered order");
        }

        _context.Orders.Remove(order);
        await _context.SaveChangesAsync();

        await _messageService.PublishAsync("order.deleted", new
        {
            OrderId = order.Id,
            OrderNumber = order.OrderNumber
        });

        return NoContent();
    }

    private string GenerateOrderNumber()
    {
        var date = DateTime.UtcNow;
        var random = new Random().Next(1000, 9999);
        return $"ORD-{date:yyyy}{date:MM}{date:dd}-{random}";
    }
}