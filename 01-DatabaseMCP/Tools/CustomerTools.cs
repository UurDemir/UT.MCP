using _01_DatabaseMCP.Data;

using Microsoft.EntityFrameworkCore;

using ModelContextProtocol.Server;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace _01_DatabaseMCP.Tools;

[McpServerToolType]
public class CustomerTools(AppDbContext db)
{
    [McpServerTool, Description("Search for customers by name, email, or city. Returns all active customers when left empty.")]
    public async Task<string> SearchCustomers([Description("Name, email or city to search for (optional)")] string? query)
    {
        var q = db.Customers.AsQueryable();

        if (!string.IsNullOrEmpty(query))
        {
            q = q.Where(c => c.FullName.Contains(query) || c.Email.Contains(query) || c.City.Contains(query));
        }

        var customers = await q.OrderBy(c => c.FullName)
            .Take(20)
            .Select(c => new
            {
                c.Id,
                c.FullName,
                c.Email,
                c.Phone,
                c.City,
                c.IsActive,
                RegisteredAt = c.RegisteredAt.ToString("yyyy-MM-dd"),
                OrderCount = c.Orders.Count

            })
            .ToListAsync();

        if (customers.Count == 0)
            return "No customers found matching the search criteria.";

        var sb = new StringBuilder();
        sb.AppendLine($"Found {customers.Count} customer(s):\n");
        foreach (var c in customers)
        {
            sb.AppendLine($"[#{c.Id}] {c.FullName}");
            sb.AppendLine($"  Email    : {c.Email}");
            sb.AppendLine($"  Phone    : {c.Phone}");
            sb.AppendLine($"  City     : {c.City}");
            sb.AppendLine($"  Status   : {(c.IsActive ? "Active" : "Inactive")}");
            sb.AppendLine($"  Joined   : {c.RegisteredAt}  |  Orders: {c.OrderCount}");
            sb.AppendLine();
        }
        return sb.ToString();
    }

    [McpServerTool, Description(
    "Returns detailed profile and order summary for a specific customer.")]
    public async Task<string> GetCustomerDetail(
    [Description("Customer ID number")] int customerId)
    {
        var customer = await db.Customers
            .Include(c => c.Orders)
            .ThenInclude(o => o.Items)
            .ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(c => c.Id == customerId);

        if (customer is null)
            return $"Customer #{customerId} not found.";

        var totalSpent = customer.Orders
            .Where(o => o.Status != "Cancelled")
            .Sum(o => o.TotalAmount);

        var lastOrder = customer.Orders
            .OrderByDescending(o => o.OrderDate)
            .FirstOrDefault();

        var sb = new StringBuilder();
        sb.AppendLine($"=== CUSTOMER DETAIL: {customer.FullName} ===");
        sb.AppendLine($"ID         : #{customer.Id}");
        sb.AppendLine($"Email      : {customer.Email}");
        sb.AppendLine($"Phone      : {customer.Phone}");
        sb.AppendLine($"City       : {customer.City}");
        sb.AppendLine($"Status     : {(customer.IsActive ? "Active" : "Inactive")}");
        sb.AppendLine($"Registered : {customer.RegisteredAt:yyyy-MM-dd}");
        sb.AppendLine();
        sb.AppendLine($"=== ORDER SUMMARY ===");
        sb.AppendLine($"Total Orders : {customer.Orders.Count}");
        sb.AppendLine($"Total Spent  : ${totalSpent:N2}");
        if (lastOrder is not null)
        {
            sb.AppendLine($"Last Order   : {lastOrder.OrderDate:yyyy-MM-dd} — {lastOrder.Status} — ${lastOrder.TotalAmount:N2}");
        }
        return sb.ToString();
    }
}
