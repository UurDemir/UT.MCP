using _01_DatabaseMCP.Models;

using System;
using System.Collections.Generic;
using System.Text;

namespace _01_DatabaseMCP.Data;

public static class SeedData
{
    public static void Seed(AppDbContext db)
    {
        if (db.Customers.Any()) return;

        var products = new List<Product>
        {
            new() { Id = 1,  Name = "Laptop Pro 15",          Category = "Electronics", Price = 1299m,  StockQuantity = 15,  Sku = "ELK-001" },
            new() { Id = 2,  Name = "Mechanical Keyboard",    Category = "Electronics", Price = 89m,    StockQuantity = 8,   Sku = "ELK-002" },
            new() { Id = 3,  Name = "4K Monitor 27\"",        Category = "Electronics", Price = 449m,   StockQuantity = 5,   Sku = "ELK-003" },
            new() { Id = 4,  Name = "Wireless Mouse",         Category = "Electronics", Price = 39m,    StockQuantity = 30,  Sku = "ELK-004" },
            new() { Id = 5,  Name = "USB-C Hub 7-Port",       Category = "Electronics", Price = 49m,    StockQuantity = 22,  Sku = "ELK-005" },
            new() { Id = 6,  Name = "Ergonomic Office Chair", Category = "Furniture",   Price = 350m,   StockQuantity = 3,   Sku = "FRN-001" },
            new() { Id = 7,  Name = "Adjustable Standing Desk",Category = "Furniture",  Price = 520m,   StockQuantity = 2,   Sku = "FRN-002" },
            new() { Id = 8,  Name = "Whiteboard 120x80",      Category = "Stationery",  Price = 75m,    StockQuantity = 12,  Sku = "STN-001" },
            new() { Id = 9,  Name = "Fountain Pen Set",       Category = "Stationery",  Price = 28m,    StockQuantity = 45,  Sku = "STN-002" },
            new() { Id = 10, Name = "Webcam 1080p",           Category = "Electronics", Price = 79m,    StockQuantity = 7,   Sku = "ELK-006" },
            new() { Id = 11, Name = "Noise Cancelling Headset",Category = "Electronics",Price = 199m,   StockQuantity = 9,   Sku = "ELK-007" },
            new() { Id = 12, Name = "External SSD 1TB",       Category = "Electronics", Price = 110m,   StockQuantity = 18,  Sku = "ELK-008" },
            new() { Id = 13, Name = "Laptop Bag 15\"",        Category = "Accessories", Price = 55m,    StockQuantity = 0,   Sku = "ACC-001" },
            new() { Id = 14, Name = "Screen Cleaning Kit",    Category = "Accessories", Price = 12m,    StockQuantity = 60,  Sku = "ACC-002" },
            new() { Id = 15, Name = "HDMI Cable 2m",          Category = "Accessories", Price = 9m,     StockQuantity = 4,   Sku = "ACC-003" },
        };

        var customers = new List<Customer>
        {
            new() { Id = 1,  FullName = "Alice Johnson",   Email = "alice.johnson@example.com",   Phone = "555-101-0001", City = "New York",    RegisteredAt = new DateTime(2022, 3, 15) },
            new() { Id = 2,  FullName = "Bob Smith",       Email = "bob.smith@example.com",       Phone = "555-101-0002", City = "Chicago",     RegisteredAt = new DateTime(2022, 5, 20) },
            new() { Id = 3,  FullName = "Charlie Brown",   Email = "charlie.brown@example.com",   Phone = "555-101-0003", City = "Los Angeles", RegisteredAt = new DateTime(2022, 7, 10) },
            new() { Id = 4,  FullName = "Diana Prince",    Email = "diana.prince@example.com",    Phone = "555-101-0004", City = "Houston",     RegisteredAt = new DateTime(2022, 9, 5)  },
            new() { Id = 5,  FullName = "Ethan Hunt",      Email = "ethan.hunt@example.com",      Phone = "555-101-0005", City = "Miami",       RegisteredAt = new DateTime(2022, 11, 1) },
            new() { Id = 6,  FullName = "Fiona Green",     Email = "fiona.green@example.com",     Phone = "555-101-0006", City = "New York",    RegisteredAt = new DateTime(2023, 1, 18) },
            new() { Id = 7,  FullName = "George Miller",   Email = "george.miller@example.com",   Phone = "555-101-0007", City = "Denver",      RegisteredAt = new DateTime(2023, 2, 28) },
            new() { Id = 8,  FullName = "Hannah Davis",    Email = "hannah.davis@example.com",    Phone = "555-101-0008", City = "Austin",      RegisteredAt = new DateTime(2023, 4, 12) },
            new() { Id = 9,  FullName = "Ian Cooper",      Email = "ian.cooper@example.com",      Phone = "555-101-0009", City = "Chicago",     RegisteredAt = new DateTime(2023, 6, 3)  },
            new() { Id = 10, FullName = "Julia Roberts",   Email = "julia.roberts@example.com",   Phone = "555-101-0010", City = "New York",    RegisteredAt = new DateTime(2023, 8, 22) },
            new() { Id = 11, FullName = "Kevin Hart",      Email = "kevin.hart@techcorp.com",     Phone = "555-101-0011", City = "Los Angeles", RegisteredAt = new DateTime(2023, 9, 14) },
            new() { Id = 12, FullName = "Laura Wilson",    Email = "laura.wilson@startup.io",     Phone = "555-101-0012", City = "New York",    RegisteredAt = new DateTime(2023, 10, 7) },
            new() { Id = 13, FullName = "Mike Turner",     Email = "mike.turner@example.com",     Phone = "555-101-0013", City = "Seattle",     RegisteredAt = new DateTime(2023, 11, 30), IsActive = false },
            new() { Id = 14, FullName = "Nancy White",     Email = "nancy.white@example.com",     Phone = "555-101-0014", City = "Portland",    RegisteredAt = new DateTime(2024, 1, 9)  },
            new() { Id = 15, FullName = "Oliver Stone",    Email = "oliver.stone@devagency.com",  Phone = "555-101-0015", City = "New York",    RegisteredAt = new DateTime(2024, 2, 14) },
        };

        db.Products.AddRange(products);
        db.Customers.AddRange(customers);
        db.SaveChanges();

        var now = DateTime.Now;
        var rnd = new Random(42);
        var statuses = new[] { "Delivered", "Delivered", "Delivered", "Shipped", "Processing", "Pending", "Cancelled" };
        var cities = new[] { "New York", "Chicago", "Los Angeles", "Houston", "Miami", "Denver" };

        int orderId = 1;
        int itemId = 1;
        var orders = new List<Order>();
        var orderItems = new List<OrderItem>();

        for (int i = 0; i < 180; i++)
        {
            var customerId = rnd.Next(1, 16);
            var daysAgo = rnd.Next(1, 365);
            var orderDate = now.AddDays(-daysAgo);
            var itemCount = rnd.Next(1, 4);
            var status = statuses[rnd.Next(statuses.Length)];

            var order = new Order
            {
                Id = orderId++,
                CustomerId = customerId,
                OrderDate = orderDate,
                Status = status,
                ShippingCity = cities[rnd.Next(cities.Length)],
            };

            decimal total = 0;
            var usedProductIds = new HashSet<int>();
            for (int j = 0; j < itemCount; j++)
            {
                int productId;
                do { productId = rnd.Next(1, 16); } while (usedProductIds.Contains(productId));
                usedProductIds.Add(productId);

                var product = products.First(p => p.Id == productId);
                var qty = rnd.Next(1, 4);
                var unitPrice = product.Price;
                total += qty * unitPrice;

                orderItems.Add(new OrderItem
                {
                    Id = itemId++,
                    OrderId = order.Id,
                    ProductId = productId,
                    Quantity = qty,
                    UnitPrice = unitPrice
                });
            }

            order.TotalAmount = total;
            orders.Add(order);
        }

        db.Orders.AddRange(orders);
        db.OrderItems.AddRange(orderItems);
        db.SaveChanges();
    }
}
