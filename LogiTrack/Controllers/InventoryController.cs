using System.Diagnostics;
using LogiTrack.Data;
using LogiTrack.DTOs.Inventory;
using LogiTrack.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace LogiTrack.Controllers;

[ApiController]
[Route("api/inventory")]
[Authorize]
public class InventoryController(
    LogiTrackContext context,
    IMemoryCache cache,
    ILogger<InventoryController> logger) : ControllerBase
{
    private const string InventoryListCacheKey = "inventory:list";

    [HttpGet]
    public async Task<ActionResult<IEnumerable<InventoryItem>>> GetInventoryItems()
    {
        var stopwatch = Stopwatch.StartNew();

        if (cache.TryGetValue(InventoryListCacheKey, out IReadOnlyList<InventoryItem>? cachedItems) && cachedItems is not null)
        {
            stopwatch.Stop();
            Response.Headers["X-Cache"] = "HIT";
            Response.Headers["X-Elapsed-Ms"] = stopwatch.ElapsedMilliseconds.ToString();
            logger.LogInformation("Inventory list served from cache in {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);
            return Ok(cachedItems);
        }

        var items = await context.InventoryItems
            .AsNoTracking()
            .OrderBy(item => item.ItemId)
            .ToListAsync();

        cache.Set(InventoryListCacheKey, items, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
        });

        stopwatch.Stop();
        Response.Headers["X-Cache"] = "MISS";
        Response.Headers["X-Elapsed-Ms"] = stopwatch.ElapsedMilliseconds.ToString();
        logger.LogInformation("Inventory list queried from database in {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);

        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<InventoryItem>> GetInventoryItemById(int id)
    {
        var item = await context.InventoryItems
            .AsNoTracking()
            .FirstOrDefaultAsync(existingItem => existingItem.ItemId == id);

        if (item is null)
        {
            return NotFound($"Inventory item with ID {id} was not found.");
        }

        return Ok(item);
    }

    [HttpPost]
    [Authorize(Roles = "Manager")]
    public async Task<ActionResult<InventoryItem>> CreateInventoryItem([FromBody] CreateInventoryItemRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Location))
        {
            return BadRequest("Name and Location are required.");
        }

        var item = new InventoryItem
        {
            Name = request.Name.Trim(),
            Quantity = request.Quantity,
            Location = request.Location.Trim()
        };

        context.InventoryItems.Add(item);
        await context.SaveChangesAsync();
        cache.Remove(InventoryListCacheKey);

        return CreatedAtAction(nameof(GetInventoryItemById), new { id = item.ItemId }, item);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> DeleteInventoryItem(int id)
    {
        var item = await context.InventoryItems.FirstOrDefaultAsync(existingItem => existingItem.ItemId == id);
        if (item is null)
        {
            return NotFound($"Inventory item with ID {id} was not found.");
        }

        context.InventoryItems.Remove(item);
        await context.SaveChangesAsync();
        cache.Remove(InventoryListCacheKey);

        return NoContent();
    }
}

