using System.ComponentModel;
using System.Text;

using _01_DatabaseMCP.Data;

using Microsoft.EntityFrameworkCore;

using ModelContextProtocol.Server;

namespace _01_DatabaseMCP.Tools;

[McpServerToolType]
public class ReportTools(AppDbContext db)
{
    [McpServerTool, Description(
        "Generates a monthly sales report showing total revenue, order count and average basket size. " +
        "Uses the current month when month and year are omitted.")]
    public async Task<string> GetSalesReport(
        [Description("Month (1-12). Defaults to current month if omitted.")] int? month = null,
        [Description("Year (e.g. 2024). Defaults to current year if omitted.")] int? year = null)
    {
        var targetMonth = month ?? DateTime.Now.Month;
        var targetYear = year ?? DateTime.Now.Year;

        var startDate = new DateTime(targetYear, targetMonth, 1);
        var endDate = startDate.AddMonths(1);

        var orders = await db.Orders
            .Where(o => o.OrderDate >= startDate && o.OrderDate < endDate)
            .Include(o => o.Items)
            .ThenInclude(i => i.Product)
            .ToListAsync();

        var delivered = orders.Where(o => o.Status == "Delivered").ToList();
        var cancelled = orders.Where(o => o.Status == "Cancelled").ToList();
        var active = orders.Where(o => o.Status != "Cancelled").ToList();

        var totalRevenue = delivered.Sum(o => o.TotalAmount);
        var avgBasket = active.Count > 0 ? active.Average(o => o.TotalAmount) : 0;

        var productSales = orders
            .Where(o => o.Status != "Cancelled")
            .SelectMany(o => o.Items)
            .GroupBy(i => i.Product.Name)
            .Select(g => new { Product = g.Key, Qty = g.Sum(i => i.Quantity), Revenue = g.Sum(i => i.Quantity * i.UnitPrice) })
            .OrderByDescending(x => x.Revenue)
            .Take(5)
            .ToList();

        var sb = new StringBuilder();
        sb.AppendLine($"=== {startDate:MMMM yyyy} SALES REPORT ===");
        sb.AppendLine($"Total Orders      : {orders.Count}");
        sb.AppendLine($"  Completed       : {delivered.Count}");
        sb.AppendLine($"  Cancelled       : {cancelled.Count}");
        sb.AppendLine($"  In Progress     : {active.Count - delivered.Count}");
        sb.AppendLine($"Total Revenue     : ${totalRevenue:N2}");
        sb.AppendLine($"Avg. Basket Size  : ${avgBasket:N2}");
        sb.AppendLine();
        sb.AppendLine("Top 5 Best-Selling Products:");
        foreach (var p in productSales)
            sb.AppendLine($"  {p.Product,-35} {p.Qty,4} units   ${p.Revenue,10:N2}");

        return sb.ToString();
    }

    [McpServerTool, Description(
        "Lists the all-time best-selling products ranked by quantity sold.")]
    public async Task<string> GetTopProducts(
        [Description("How many products to list (default 10)")] int limit = 10)
    {
        var results = await db.OrderItems
            .Include(oi => oi.Product)
            .Where(oi => oi.Order.Status != "Cancelled")
            .GroupBy(oi => new { oi.ProductId, oi.Product.Name, oi.Product.Category, oi.Product.Price })
            .Select(g => new
            {
                g.Key.Name,
                g.Key.Category,
                g.Key.Price,
                TotalQty = g.Sum(i => i.Quantity),
                TotalRevenue = g.Sum(i => i.Quantity * i.UnitPrice),
                OrderCount = g.Select(i => i.OrderId).Distinct().Count()
            })
            .OrderByDescending(x => x.TotalQty)
            .Take(limit)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine($"=== TOP {limit} BEST-SELLING PRODUCTS ===\n");
        int rank = 1;
        foreach (var p in results)
        {
            sb.AppendLine($"{rank++,2}. {p.Name}");
            sb.AppendLine($"    Category     : {p.Category}");
            sb.AppendLine($"    Unit Price   : ${p.Price:N2}");
            sb.AppendLine($"    Units Sold   : {p.TotalQty}  (in {p.OrderCount} order(s))");
            sb.AppendLine($"    Total Revenue: ${p.TotalRevenue:N2}");
            sb.AppendLine();
        }
        return sb.ToString();
    }

    [McpServerTool, Description(
        "Lists active products whose stock quantity is at or below a given threshold. " +
        "Useful for supply chain planning.")]
    public async Task<string> GetLowStockProducts(
        [Description("Stock threshold — products at or below this quantity are listed (default 10)")] int threshold = 10)
    {
        var products = await db.Products
            .Where(p => p.IsActive && p.StockQuantity <= threshold)
            .OrderBy(p => p.StockQuantity)
            .ToListAsync();

        if (products.Count == 0)
            return $"No active products with stock at or below {threshold} units.";

        var sb = new StringBuilder();
        sb.AppendLine($"=== LOW STOCK ALERT (threshold: {threshold} units) ===\n");
        foreach (var p in products)
        {
            var urgency = p.StockQuantity == 0 ? "!!! OUT OF STOCK !!!" : p.StockQuantity <= 3 ? "CRITICAL" : "LOW";
            sb.AppendLine($"[{urgency}] {p.Name}");
            sb.AppendLine($"  SKU      : {p.Sku}");
            sb.AppendLine($"  Category : {p.Category}");
            sb.AppendLine($"  Stock    : {p.StockQuantity} units");
            sb.AppendLine($"  Price    : ${p.Price:N2}");
            sb.AppendLine();
        }
        return sb.ToString();
    }
}
