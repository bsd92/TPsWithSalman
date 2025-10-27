using System;
using System.Text.Json.Serialization;

namespace ProductApi.Models;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? SupplierId { get; set; }
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public int ReorderLevel { get; set; } = 10;
    public string? Category { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    // Navigation property
	[JsonIgnore]
    public Supplier? Supplier { get; set; }
}
