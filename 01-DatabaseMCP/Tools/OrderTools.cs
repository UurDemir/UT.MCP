using System.ComponentModel;
using System.Text;

using _01_DatabaseMCP.Data;

using Microsoft.EntityFrameworkCore;

using ModelContextProtocol.Server;

namespace _01_DatabaseMCP.Tools;

[McpServerToolType]
public class OrderTools(AppDbContext db)
{
    [McpServerTool, Description(
        "Filter and list orders. " +
        "Supports filtering by customer ID, status (Pending/Processing/Shipped/Delivered/Cancelled), " +
        "and date range. Omitted parameters are not applied as filters.")]
    public async Task<string> GetOrders(
        [Description("Customer ID (optional)")] int? customerId = null,
        [Description("Order status: Pending, Processing, Shipped, Delivered, Cancelled (optional)")] string? status = null,
        [Description("Start date in YYYY-MM-DD format (optional)")] string? dateFrom = null,
        [Description("End date in YYYY-MM-DD format (optional)")] string? dateTo = null,
        [Description("Maximum number of results (default 20)")] int limit = 20)
    {
        var q = db.Orders
            .Include(o => o.Customer)
            .Include(o => o.Items)
            .AsQueryable();

        if (customerId.HasValue)
            q = q.Where(o => o.CustomerId == customerId.Value);

        if (!string.IsNullOrWhiteSpace(status))
            q = q.Where(o => o.Status == status);

        if (DateTime.TryParse(dateFrom, out var from))
            q = q.Where(o => o.OrderDate >= from);

        if (DateTime.TryParse(dateTo, out var to))
            q = q.Where(o => o.OrderDate <= to.AddDays(1));

        var orders = await q
            .OrderByDescending(o => o.OrderDate)
            .Take(limit)
            .ToListAsync();

        if (orders.Count == 0)
            return "No orders found matching the specified criteria.";

        var sb = new StringBuilder();
        sb.AppendLine($"Listed {orders.Count} order(s):\n");
        foreach (var o in orders)
        {
            sb.AppendLine($"Order #{o.Id:D5}  |  {o.OrderDate:yyyy-MM-dd}  |  {o.Status}");
            sb.AppendLine($"  Customer   : {o.Customer.FullName}");
            sb.AppendLine($"  Items      : {o.Items.Sum(i => i.Quantity)} units ({o.Items.Count} line item(s))");
            sb.AppendLine($"  Amount     : ${o.TotalAmount:N2}");
            sb.AppendLine($"  Ship To    : {o.ShippingCity}");
            sb.AppendLine();
        }
        return sb.ToString();
    }

    [McpServerTool, Description(
        "Returns full details of a specific order including all line items, prices and customer info.")]
    public async Task<string> GetOrderDetail(
        [Description("Order ID number")] int orderId)
    {
        var order = await db.Orders
            .Include(o => o.Customer)
            .Include(o => o.Items)
            .ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order is null)
            return $"Order #{orderId} not found.";

        var sb = new StringBuilder();
        sb.AppendLine($"=== ORDER DETAIL #{order.Id:D5} ===");
        sb.AppendLine($"Date       : {order.OrderDate:yyyy-MM-dd HH:mm}");
        sb.AppendLine($"Status     : {order.Status}");
        sb.AppendLine($"Ship To    : {order.ShippingCity}");
        sb.AppendLine();
        sb.AppendLine($"Customer   : {order.Customer.FullName}");
        sb.AppendLine($"Email      : {order.Customer.Email}");
        sb.AppendLine();
        sb.AppendLine("--- LINE ITEMS ---");
        foreach (var item in order.Items)
        {
            sb.AppendLine($"  {item.Product.Name,-35} {item.Quantity,3} x ${item.UnitPrice,9:N2}  =  ${item.Quantity * item.UnitPrice,10:N2}");
        }
        sb.AppendLine(new string('-', 60));
        sb.AppendLine($"  {"TOTAL",-50} ${order.TotalAmount,10:N2}");
        return sb.ToString();
    }
}
