using Microsoft.EntityFrameworkCore;
using StockManagement.API.Models;

namespace StockManagement.API.Data;

public class StockContext : DbContext
{
    public StockContext(DbContextOptions<StockContext> options) : base(options) { }

    public DbSet<User> Users { get; set; }
    public DbSet<Supplier> Suppliers { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderItem> OrderItems { get; set; }
    public DbSet<StockMovement> StockMovements { get; set; }
    public DbSet<ActivityLog> ActivityLogs { get; set; }
    public DbSet<Alert> Alerts { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configuration des noms de tables en minuscules pour PostgreSQL
        modelBuilder.Entity<User>().ToTable("users");
        modelBuilder.Entity<Supplier>().ToTable("suppliers");
        modelBuilder.Entity<Product>().ToTable("products");
        modelBuilder.Entity<Order>().ToTable("orders");
        modelBuilder.Entity<OrderItem>().ToTable("orderitems");
        modelBuilder.Entity<StockMovement>().ToTable("stockmovements");
        modelBuilder.Entity<ActivityLog>().ToTable("activitylogs");
        modelBuilder.Entity<Alert>().ToTable("alerts");

        // Configuration des noms de colonnes en minuscules pour PostgreSQL
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entity.GetProperties())
            {
                property.SetColumnName(property.Name.ToLower());

                // Configure DateTime properties to use timestamp without time zone
                if (property.ClrType == typeof(DateTime) || property.ClrType == typeof(DateTime?))
                {
                    property.SetColumnType("timestamp without time zone");
                }
            }
        }

        // Configuration spécifique pour les relations avec noms de colonnes
        modelBuilder.Entity<Product>()
            .Property(p => p.SupplierId)
            .HasColumnName("supplierid");

        // Configuration des indexes
        modelBuilder.Entity<Product>()
            .HasIndex(p => p.SKU)
            .IsUnique();

        modelBuilder.Entity<Order>()
            .HasIndex(o => o.OrderNumber)
            .IsUnique();

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // Configuration des relations
        modelBuilder.Entity<Product>()
            .HasOne(p => p.Supplier)
            .WithMany(s => s.Products)
            .HasForeignKey(p => p.SupplierId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Order>()
            .HasOne(o => o.Supplier)
            .WithMany(s => s.Orders)
            .HasForeignKey(o => o.SupplierId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Order>()
            .HasOne(o => o.Creator)
            .WithMany(u => u.Orders)
            .HasForeignKey(o => o.CreatedBy)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<OrderItem>()
            .HasOne(oi => oi.Order)
            .WithMany(o => o.OrderItems)
            .HasForeignKey(oi => oi.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<OrderItem>()
            .HasOne(oi => oi.Product)
            .WithMany(p => p.OrderItems)
            .HasForeignKey(oi => oi.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<StockMovement>()
            .HasOne(sm => sm.Product)
            .WithMany(p => p.StockMovements)
            .HasForeignKey(sm => sm.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<StockMovement>()
            .HasOne(sm => sm.Creator)
            .WithMany(u => u.StockMovements)
            .HasForeignKey(sm => sm.CreatedBy)
            .OnDelete(DeleteBehavior.SetNull);

        // Relations pour ActivityLog
        modelBuilder.Entity<ActivityLog>()
            .HasOne(al => al.User)
            .WithMany()
            .HasForeignKey(al => al.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        // Relations pour Alert
        modelBuilder.Entity<Alert>()
            .HasOne(a => a.Product)
            .WithMany()
            .HasForeignKey(a => a.ProductId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Alert>()
            .HasOne(a => a.Supplier)
            .WithMany()
            .HasForeignKey(a => a.SupplierId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Alert>()
            .HasOne(a => a.AssignedUser)
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Alert>()
            .HasOne(a => a.ResolvedByUser)
            .WithMany()
            .HasForeignKey(a => a.ResolvedBy)
            .OnDelete(DeleteBehavior.SetNull);

        // Index pour performance
        modelBuilder.Entity<ActivityLog>()
            .HasIndex(al => al.CreatedAt);

        modelBuilder.Entity<Alert>()
            .HasIndex(a => new { a.Type, a.IsRead, a.CreatedAt });
    }
}