using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StockManagement.API.Models;

[Table("Suppliers")]
public class Supplier
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(255)]
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(255)]
    [Column("contactemail")]
    public string? ContactEmail { get; set; }

    [StringLength(20)]
    [Column("contactphone")]
    public string? ContactPhone { get; set; }

    [Column("address")]
    public string? Address { get; set; }

    [StringLength(100)]
    [Column("city")]
    public string? City { get; set; }

    [StringLength(20)]
    [Column("postalcode")]
    public string? PostalCode { get; set; }

    [StringLength(100)]
    [Column("country")]
    public string Country { get; set; } = "France";

    [Column("isactive")]
    public bool IsActive { get; set; } = true;

    [Column("createdat")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [Column("updatedat")]
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    // Navigation properties
    public virtual ICollection<Product> Products { get; set; } = new List<Product>();
    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}