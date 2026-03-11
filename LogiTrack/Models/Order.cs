using System.ComponentModel.DataAnnotations;

namespace LogiTrack.Models;

public class Order
{
    [Key]
    public int OrderId { get; set; }

    [Required]
    [MaxLength(100)]
    public string CustomerName { get; set; } = string.Empty;

    public DateTime DatePlaced { get; set; }

    [MaxLength(80)]
    public string? SessionId { get; set; }

    [Required]
    public List<InventoryItem> List { get; set; } = [];

    public void AddItem(InventoryItem item)
    {
        if (List.All(existingItem => existingItem.ItemId != item.ItemId))
        {
            List.Add(item);
        }
    }

    public void RemoveItem(int itemId)
    {
        var itemToRemove = List.FirstOrDefault(item => item.ItemId == itemId);
        if (itemToRemove is not null)
        {
            List.Remove(itemToRemove);
        }
    }

    public string GetOrderSummary()
    {
        return $"Order #{OrderId} for {CustomerName} | Items: {List.Count} | Placed: {DatePlaced:M/d/yyyy}";
    }
}


