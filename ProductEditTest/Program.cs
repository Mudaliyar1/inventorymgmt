using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using InventoryManagementSystem.Configuration;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("=== DIAGNOSTIC: VIVO PRODUCTS & PO ===");
        
        var envPath = @"D:\inventorymgmt\.env";
        if (File.Exists(envPath))
        {
            foreach (var line in File.ReadAllLines(envPath))
            {
                var trimmedLine = line.Trim();
                if (string.IsNullOrEmpty(trimmedLine) || trimmedLine.StartsWith("#"))
                    continue;

                var parts = trimmedLine.Split('=', 2, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 2)
                {
                    Environment.SetEnvironmentVariable(parts[0].Trim(), parts[1].Trim());
                }
            }
        }

        var connString = Environment.GetEnvironmentVariable("MONGODB_CONNECTION_STRING");
        Console.WriteLine($"ConnectionString loaded: {(!string.IsNullOrEmpty(connString))}");

        var mongoSettings = Options.Create(new MongoDbSettings
        {
            ConnectionString = connString,
            DatabaseName = "SIMS_Db"
        });
        var context = new MongoDbContext(mongoSettings);

        // 1. Find all vivo products
        var products = await context.Products.Find(p => p.Name.Contains("vivo") || p.Code.Contains("VIVO") || p.Barcode == "890172657842").ToListAsync();
        Console.WriteLine($"Found {products.Count} products:");
        foreach (var p in products)
        {
            Console.WriteLine($"ID: {p.Id} | Name: {p.Name} | Code: {p.Code} | Barcode: {p.Barcode} | SupplierId: '{p.SupplierId}' | CurrentStock: {p.CurrentStock} | Variants count: {p.Variants?.Count} | TenantId: {p.TenantId} | CreatedDate: {p.CreatedDate}");
            if (p.Variants != null)
            {
                foreach (var v in p.Variants)
                {
                    Console.WriteLine($"   Variant: {v.VariantId} | RAM: {v.Ram} | Storage: {v.Storage} | Stock: {v.CurrentStock} | Colors: {v.Colors?.Count}");
                    if (v.Colors != null)
                    {
                        foreach (var c in v.Colors)
                        {
                            Console.WriteLine($"      Color: {c.ColorId} | Name: {c.Name} | Stock: {c.CurrentStock}");
                        }
                    }
                }
            }
        }

        // 2. Find PO-20261120-0001
        var orders = await context.SupplierOrders.Find(o => o.OrderNumber == "PO-20261120-0001" || o.OrderNumber.Contains("20261120")).ToListAsync();
        Console.WriteLine($"\nFound {orders.Count} orders:");
        foreach (var o in orders)
        {
            Console.WriteLine($"PO: {o.OrderNumber} | Status: {o.Status} | SupplierStockDeducted: {o.SupplierStockDeducted} | AdminStockIngested: {o.AdminStockIngested} | DeliveredAt: {o.DeliveredAt}");
            if (o.Items != null)
            {
                foreach (var item in o.Items)
                {
                    Console.WriteLine($"   Item: {item.ProductName} | ProductId: {item.ProductId} | Qty: {item.Quantity} | Variant: {item.Variant} | Color: {item.Color}");
                }
            }
        }

        // 3. Find Stock Transactions
        var txs = await context.StockTransactions.Find(t => t.ProductName.Contains("vivo") || t.ProductCode.Contains("VIVO")).ToListAsync();
        Console.WriteLine($"\nFound {txs.Count} stock transactions:");
        foreach (var t in txs)
        {
            Console.WriteLine($"TX ID: {t.Id} | ProductId: {t.ProductId} | Name: {t.ProductName} | Qty: {t.Quantity} | PrevStock: {t.PreviousStock} | CurrStock: {t.CurrentStock} | Reason: {t.Reason} | ExecutedBy: {t.ExecutedBy} | Timestamp: {t.Timestamp}");
        }
    }
}
