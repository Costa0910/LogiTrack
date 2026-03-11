using System.ComponentModel.DataAnnotations;

namespace LogiTrack.DTOs.Orders;

public class CreateOrderRequest
{
    [Required]
    [MaxLength(100)]
    public string CustomerName { get; set; } = string.Empty;

    public DateTime DatePlaced { get; set; }

    [MinLength(1)]
    public List<int> ItemIds { get; set; } = [];

    [MaxLength(80)]
    public string? SessionId { get; set; }
}

