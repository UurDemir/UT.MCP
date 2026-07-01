namespace _01_DatabaseMCP.Models;

public class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public DateTime OrderDate { get; set; }
    public string Status { get; set; } = string.Empty; // Pending, Processing, Shipped, Delivered, Cancelled
    public decimal TotalAmount { get; set; }
    public string ShippingCity { get; set; } = string.Empty;
    public string? Notes { get; set; }

    public ICollection<OrderItem> Items { get; set; } = [];
}
