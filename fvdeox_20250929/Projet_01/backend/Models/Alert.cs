using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StockManagement.API.Models;

[Table("Alerts")]
public class Alert
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(50)]
    public string Type { get; set; } = string.Empty; // LOW_STOCK, OUT_OF_STOCK, EXPIRED, etc.

    [Required]
    [StringLength(500)]
    public string Message { get; set; } = string.Empty;

    [StringLength(20)]
    public string Severity { get; set; } = "INFO"; // INFO, WARNING, CRITICAL

    public int? ProductId { get; set; }

    public int? SupplierId { get; set; }

    public int? UserId { get; set; } // Utilisateur assigné à l'alerte

    public bool IsRead { get; set; } = false;

    public bool IsResolved { get; set; } = false;

    public string? Metadata { get; set; } // JSON pour données supplémentaires

    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime? ReadAt { get; set; }

    public DateTime? ResolvedAt { get; set; }

    public int? ResolvedBy { get; set; }

    // Navigation properties
    [ForeignKey("ProductId")]
    public virtual Product? Product { get; set; }

    [ForeignKey("SupplierId")]
    public virtual Supplier? Supplier { get; set; }

    [ForeignKey("UserId")]
    public virtual User? AssignedUser { get; set; }

    [ForeignKey("ResolvedBy")]
    public virtual User? ResolvedByUser { get; set; }
}