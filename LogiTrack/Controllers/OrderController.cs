using System.Diagnostics;
using LogiTrack.Data;
using LogiTrack.DTOs.Orders;
using LogiTrack.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrderController(
    LogiTrackContext context,
    ILogger<OrderController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<OrderReadDto>>> GetOrders()
    {
        var stopwatch = Stopwatch.StartNew();

        var orders = await context.Orders
            .AsNoTracking()
            .OrderBy(order => order.OrderId)
            .Select(order => new OrderReadDto
            {
                OrderId = order.OrderId,
                CustomerName = order.CustomerName,
                DatePlaced = order.DatePlaced,
                SessionId = order.SessionId,
                Items = order.List
                    .OrderBy(item => item.ItemId)
                    .Select(item => new OrderItemDto
                    {
                        ItemId = item.ItemId,
                        Name = item.Name,
                        Quantity = item.Quantity,
                        Location = item.Location
                    })
                    .ToList()
            })
            .ToListAsync();

        stopwatch.Stop();
        Response.Headers["X-Elapsed-Ms"] = stopwatch.ElapsedMilliseconds.ToString();
        Response.Headers["X-Query-Mode"] = "ProjectedNoTracking";
        logger.LogInformation("Orders list query completed in {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);

        return Ok(orders);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderReadDto>> GetOrderById(int id)
    {
        var stopwatch = Stopwatch.StartNew();

        var order = await context.Orders
            .AsNoTracking()
            .Where(existingOrder => existingOrder.OrderId == id)
            .Select(existingOrder => new OrderReadDto
            {
                OrderId = existingOrder.OrderId,
                CustomerName = existingOrder.CustomerName,
                DatePlaced = existingOrder.DatePlaced,
                SessionId = existingOrder.SessionId,
                Items = existingOrder.List
                    .OrderBy(item => item.ItemId)
                    .Select(item => new OrderItemDto
                    {
                        ItemId = item.ItemId,
                        Name = item.Name,
                        Quantity = item.Quantity,
                        Location = item.Location
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        stopwatch.Stop();
        Response.Headers["X-Elapsed-Ms"] = stopwatch.ElapsedMilliseconds.ToString();
        Response.Headers["X-Query-Mode"] = "ProjectedNoTracking";
        logger.LogInformation("Order lookup for ID {OrderId} completed in {ElapsedMs}ms", id, stopwatch.ElapsedMilliseconds);

        if (order is null)
        {
            return NotFound($"Order with ID {id} was not found.");
        }

        return Ok(order);
    }

    [HttpPost]
    [Authorize(Roles = "Manager")]
    public async Task<ActionResult<Order>> CreateOrder([FromBody] CreateOrderRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerName))
        {
            return BadRequest("CustomerName is required.");
        }

        if (request.ItemIds.Count == 0)
        {
            return BadRequest("At least one inventory item ID is required to create an order.");
        }

        var distinctItemIds = request.ItemIds.Distinct().ToList();
        var items = await context.InventoryItems
            .Where(item => distinctItemIds.Contains(item.ItemId))
            .ToListAsync();

        var missingIds = distinctItemIds.Except(items.Select(item => item.ItemId)).ToList();
        if (missingIds.Count > 0)
        {
            return NotFound($"Inventory item IDs not found: {string.Join(", ", missingIds)}");
        }

        var order = new Order
        {
            CustomerName = request.CustomerName.Trim(),
            DatePlaced = request.DatePlaced == default ? DateTime.UtcNow : request.DatePlaced,
            SessionId = string.IsNullOrWhiteSpace(request.SessionId) ? null : request.SessionId.Trim()
        };

        foreach (var item in items)
        {
            order.AddItem(item);
        }

        context.Orders.Add(order);
        await context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetOrderById), new { id = order.OrderId }, order);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> DeleteOrder(int id)
    {
        var order = await context.Orders.FirstOrDefaultAsync(existingOrder => existingOrder.OrderId == id);

        if (order is null)
        {
            return NotFound($"Order with ID {id} was not found.");
        }

        context.Orders.Remove(order);
        await context.SaveChangesAsync();

        return NoContent();
    }
}

