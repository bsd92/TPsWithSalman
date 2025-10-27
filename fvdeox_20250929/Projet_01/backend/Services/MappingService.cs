using StockManagement.API.DTOs;
using StockManagement.API.Models;

namespace StockManagement.API.Services;

public interface IMappingService
{
    ProductDto ToProductDto(Product product);
    SupplierDto ToSupplierDto(Supplier supplier);
    OrderDto ToOrderDto(Order order);
    UserDto ToUserDto(User user);

    Product ToProduct(CreateProductDto dto);
    Supplier ToSupplier(CreateSupplierDto dto);
    Order ToOrder(CreateOrderDto dto);
    User ToUser(CreateUserDto dto);

    void UpdateProduct(Product product, UpdateProductDto dto);
    void UpdateSupplier(Supplier supplier, UpdateSupplierDto dto);
    void UpdateOrder(Order order, UpdateOrderDto dto);
    void UpdateUser(User user, UpdateUserDto dto);
}

public class MappingService : IMappingService
{
    public ProductDto ToProductDto(Product product)
    {
        return new ProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            SKU = product.SKU,
            Price = product.Price,
            StockQuantity = product.StockQuantity,
            MinimumStock = product.MinimumStock,
            Category = product.Category,
            SupplierId = product.SupplierId,
            SupplierName = product.Supplier?.Name,
            IsActive = product.IsActive,
            CreatedAt = product.CreatedAt,
            UpdatedAt = product.UpdatedAt
        };
    }

    public SupplierDto ToSupplierDto(Supplier supplier)
    {
        return new SupplierDto
        {
            Id = supplier.Id,
            Name = supplier.Name,
            ContactEmail = supplier.ContactEmail,
            ContactPhone = supplier.ContactPhone,
            Address = supplier.Address,
            CreatedAt = supplier.CreatedAt,
            ProductCount = supplier.Products?.Count ?? 0
        };
    }

    public OrderDto ToOrderDto(Order order)
    {
        return new OrderDto
        {
            Id = order.Id,
            OrderNumber = order.OrderNumber,
            Status = order.Status,
            TotalAmount = order.TotalAmount,
            SupplierId = order.SupplierId,
            SupplierName = order.Supplier?.Name,
            CreatedBy = order.CreatedBy,
            CreatedByName = order.Creator != null ? $"{order.Creator.FirstName} {order.Creator.LastName}" : null,
            CreatedAt = order.CreatedAt,
            UpdatedAt = order.UpdatedAt,
            Items = order.OrderItems?.Select(ToOrderItemDto).ToList() ?? new List<OrderItemDto>()
        };
    }

    public UserDto ToUserDto(User user)
    {
        return new UserDto
        {
            Id = user.Id,
            Username = user.Email, // Utiliser email comme username
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Role = user.Role,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.CreatedAt // Utiliser CreatedAt comme default
        };
    }

    public Product ToProduct(CreateProductDto dto)
    {
        return new Product
        {
            Name = dto.Name,
            Description = dto.Description,
            SKU = dto.SKU,
            Price = dto.Price,
            StockQuantity = dto.StockQuantity,
            MinimumStock = dto.MinimumStock,
            Category = dto.Category,
            SupplierId = dto.SupplierId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public Supplier ToSupplier(CreateSupplierDto dto)
    {
        return new Supplier
        {
            Name = dto.Name,
            ContactEmail = dto.ContactEmail,
            ContactPhone = dto.ContactPhone,
            Address = dto.Address,
            CreatedAt = DateTime.UtcNow
        };
    }

    public Order ToOrder(CreateOrderDto dto)
    {
        var order = new Order
        {
            OrderNumber = dto.OrderNumber,
            Status = dto.Status,
            SupplierId = dto.SupplierId,
            CreatedBy = dto.CreatedBy,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        order.OrderItems = dto.Items.Select(item => new OrderItem
        {
            ProductId = item.ProductId,
            Quantity = item.Quantity,
            UnitPrice = item.UnitPrice,
            Order = order
        }).ToList();

        order.TotalAmount = order.OrderItems.Sum(item => item.Quantity * item.UnitPrice);

        return order;
    }

    public User ToUser(CreateUserDto dto)
    {
        return new User
        {
            Email = dto.Email,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Role = dto.Role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public void UpdateProduct(Product product, UpdateProductDto dto)
    {
        product.Name = dto.Name;
        product.Description = dto.Description;
        product.SKU = dto.SKU;
        product.Price = dto.Price;
        product.StockQuantity = dto.StockQuantity;
        product.MinimumStock = dto.MinimumStock;
        product.Category = dto.Category;
        product.SupplierId = dto.SupplierId;
        product.UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateSupplier(Supplier supplier, UpdateSupplierDto dto)
    {
        supplier.Name = dto.Name;
        supplier.ContactEmail = dto.ContactEmail;
        supplier.ContactPhone = dto.ContactPhone;
        supplier.Address = dto.Address;
    }

    public void UpdateOrder(Order order, UpdateOrderDto dto)
    {
        order.Status = dto.Status;
        order.SupplierId = dto.SupplierId;
        order.UpdatedAt = DateTime.UtcNow;

        // Update total amount based on new items
        if (dto.Items.Any())
        {
            order.TotalAmount = dto.Items.Sum(item => item.Quantity * item.UnitPrice);
        }
    }

    public void UpdateUser(User user, UpdateUserDto dto)
    {
        user.Email = dto.Email;
        user.FirstName = dto.FirstName;
        user.LastName = dto.LastName;
        user.Role = dto.Role;
        user.IsActive = dto.IsActive;
        user.UpdatedAt = DateTime.UtcNow;
    }

    private OrderItemDto ToOrderItemDto(OrderItem item)
    {
        return new OrderItemDto
        {
            Id = item.Id,
            OrderId = item.OrderId,
            ProductId = item.ProductId,
            ProductName = item.Product?.Name ?? "",
            Quantity = item.Quantity,
            UnitPrice = item.UnitPrice
        };
    }
}