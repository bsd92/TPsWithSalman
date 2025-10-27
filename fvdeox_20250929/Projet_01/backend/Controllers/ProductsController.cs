using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StockManagement.API.Data;
using StockManagement.API.DTOs;
using StockManagement.API.Models;
using StockManagement.API.Services;
using StockManagement.Services;

namespace StockManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly StockContext _context;
    private readonly ICacheService _cacheService;
    private readonly IMessageService _messageService;
    private readonly IMappingService _mapper;
    private readonly IRabbitMQService _rabbitMQService;

    public ProductsController(StockContext context, ICacheService cacheService, IMessageService messageService, IMappingService mapper, IRabbitMQService rabbitMQService)
    {
        _context = context;
        _cacheService = cacheService;
        _messageService = messageService;
        _mapper = mapper;
        _rabbitMQService = rabbitMQService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetProducts()
    {
        const string cacheKey = "products:all";

        var cachedProducts = await _cacheService.GetAsync<IEnumerable<ProductDto>>(cacheKey);
        if (cachedProducts != null)
        {
            return Ok(cachedProducts);
        }

        var products = await _context.Products
            .Include(p => p.Supplier)
            .Where(p => p.IsActive)
            .OrderBy(p => p.Name)
            .ToListAsync();

        var productDtos = products.Select(p => _mapper.ToProductDto(p)).ToList();
        await _cacheService.SetAsync(cacheKey, productDtos, TimeSpan.FromMinutes(15));

        return Ok(productDtos);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ProductDto>> GetProduct(int id)
    {
        var product = await _context.Products
            .Include(p => p.Supplier)
            .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);

        if (product == null)
        {
            return NotFound($"Product with ID {id} not found.");
        }

        return Ok(_mapper.ToProductDto(product));
    }

    [HttpPost]
    public async Task<ActionResult<ProductDto>> CreateProduct(CreateProductDto createDto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        // Vérifier l'unicité du SKU
        var existingSku = await _context.Products.AnyAsync(p => p.SKU == createDto.SKU && p.IsActive);
        if (existingSku)
        {
            return BadRequest($"A product with SKU '{createDto.SKU}' already exists.");
        }

        // Vérifier que le fournisseur existe
        if (createDto.SupplierId.HasValue)
        {
            var supplierExists = await _context.Suppliers.AnyAsync(s => s.Id == createDto.SupplierId);
            if (!supplierExists)
            {
                return BadRequest($"Supplier with ID {createDto.SupplierId} not found.");
            }
        }

        var product = _mapper.ToProduct(createDto);
        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Invalider le cache
        await _cacheService.RemoveAsync("products:all");

        // Publier un événement RabbitMQ
        await _rabbitMQService.PublishEventAsync("product.created", new
        {
            ProductId = product.Id,
            Name = product.Name,
            SKU = product.SKU,
            StockQuantity = product.StockQuantity,
            SupplierId = product.SupplierId,
            Price = product.Price
        }, "Product", product.Id);

        // Publier aussi via le service de message traditionnel pour la compatibilité
        await _messageService.PublishAsync("product.created", new
        {
            ProductId = product.Id,
            Name = product.Name,
            SKU = product.SKU,
            StockQuantity = product.StockQuantity,
            Timestamp = DateTime.UtcNow
        });

        // Vérifier si le stock est faible
        if (product.StockQuantity <= product.MinimumStock)
        {
            await _rabbitMQService.PublishEventAsync("stock.low_threshold", new
            {
                ProductId = product.Id,
                ProductName = product.Name,
                CurrentStock = product.StockQuantity,
                MinimumStock = product.MinimumStock
            }, "Product", product.Id);

            await _messageService.PublishAsync("stock.low", new
            {
                ProductId = product.Id,
                ProductName = product.Name,
                CurrentStock = product.StockQuantity,
                MinimumStock = product.MinimumStock,
                Timestamp = DateTime.UtcNow
            });
        }

        var createdProduct = await _context.Products
            .Include(p => p.Supplier)
            .FirstAsync(p => p.Id == product.Id);

        return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, _mapper.ToProductDto(createdProduct));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateProduct(int id, UpdateProductDto updateDto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var existingProduct = await _context.Products.FindAsync(id);
        if (existingProduct == null || !existingProduct.IsActive)
        {
            return NotFound($"Product with ID {id} not found.");
        }

        // Vérifier l'unicité du SKU (exclure le produit actuel)
        var skuExists = await _context.Products.AnyAsync(p => p.SKU == updateDto.SKU && p.Id != id && p.IsActive);
        if (skuExists)
        {
            return BadRequest($"A product with SKU '{updateDto.SKU}' already exists.");
        }

        // Vérifier que le fournisseur existe
        if (updateDto.SupplierId.HasValue)
        {
            var supplierExists = await _context.Suppliers.AnyAsync(s => s.Id == updateDto.SupplierId);
            if (!supplierExists)
            {
                return BadRequest($"Supplier with ID {updateDto.SupplierId} not found.");
            }
        }

        var oldStockQuantity = existingProduct.StockQuantity;
        _mapper.UpdateProduct(existingProduct, updateDto);

        await _context.SaveChangesAsync();

        // Invalider le cache
        await _cacheService.RemoveAsync("products:all");

        // Publier un événement
        await _messageService.PublishAsync("product.updated", new
        {
            ProductId = existingProduct.Id,
            Name = existingProduct.Name,
            OldStockQuantity = oldStockQuantity,
            NewStockQuantity = existingProduct.StockQuantity,
            Timestamp = DateTime.UtcNow
        });

        // Vérifier si le stock est faible
        if (existingProduct.StockQuantity <= existingProduct.MinimumStock)
        {
            await _messageService.PublishAsync("stock.low", new
            {
                ProductId = existingProduct.Id,
                ProductName = existingProduct.Name,
                CurrentStock = existingProduct.StockQuantity,
                MinimumStock = existingProduct.MinimumStock,
                Timestamp = DateTime.UtcNow
            });
        }

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product == null || !product.IsActive)
        {
            return NotFound($"Product with ID {id} not found.");
        }

        // Vérifier qu'il n'y a pas de commandes en cours pour ce produit
        var hasActiveOrders = await _context.OrderItems
            .Include(oi => oi.Order)
            .AnyAsync(oi => oi.ProductId == id && oi.Order.Status != "Delivered" && oi.Order.Status != "Cancelled");

        if (hasActiveOrders)
        {
            return BadRequest("Cannot delete product that has active orders.");
        }

        // Soft delete
        product.IsActive = false;
        product.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Invalider le cache
        await _cacheService.RemoveAsync("products:all");

        // Publier un événement
        await _messageService.PublishAsync("product.deleted", new
        {
            ProductId = product.Id,
            Name = product.Name,
            Timestamp = DateTime.UtcNow
        });

        return NoContent();
    }

    [HttpGet("low-stock")]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetLowStockProducts()
    {
        var products = await _context.Products
            .Include(p => p.Supplier)
            .Where(p => p.IsActive && p.StockQuantity <= p.MinimumStock)
            .OrderBy(p => p.StockQuantity)
            .ToListAsync();

        var productDtos = products.Select(p => _mapper.ToProductDto(p)).ToList();
        return Ok(productDtos);
    }

    [HttpGet("search")]
    public async Task<ActionResult<IEnumerable<ProductDto>>> SearchProducts([FromQuery] string? query, [FromQuery] string? category)
    {
        var productsQuery = _context.Products
            .Include(p => p.Supplier)
            .Where(p => p.IsActive);

        if (!string.IsNullOrEmpty(query))
        {
            productsQuery = productsQuery.Where(p =>
                p.Name.ToLower().Contains(query.ToLower()) ||
                p.Description!.ToLower().Contains(query.ToLower()) ||
                p.SKU.ToLower().Contains(query.ToLower()));
        }

        if (!string.IsNullOrEmpty(category))
        {
            productsQuery = productsQuery.Where(p => p.Category == category);
        }

        var products = await productsQuery.OrderBy(p => p.Name).ToListAsync();
        var productDtos = products.Select(p => _mapper.ToProductDto(p)).ToList();

        return Ok(productDtos);
    }

    [HttpGet("categories")]
    public async Task<ActionResult<IEnumerable<string>>> GetCategories()
    {
        var categories = await _context.Products
            .Where(p => p.IsActive && !string.IsNullOrEmpty(p.Category))
            .Select(p => p.Category!)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();

        return Ok(categories);
    }

    [HttpPost("{id}/adjust-stock")]
    public async Task<IActionResult> AdjustStock(int id, [FromBody] StockAdjustmentDto adjustment)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var product = await _context.Products.FindAsync(id);
        if (product == null || !product.IsActive)
        {
            return NotFound($"Product with ID {id} not found.");
        }

        var oldQuantity = product.StockQuantity;
        product.StockQuantity = adjustment.NewQuantity;
        product.UpdatedAt = DateTime.UtcNow;

        // Créer un mouvement de stock
        var stockMovement = new StockMovement
        {
            ProductId = id,
            MovementType = "Adjustment",
            Quantity = adjustment.NewQuantity - oldQuantity,
            Notes = adjustment.Reason ?? "Manual adjustment",
            CreatedAt = DateTime.UtcNow
        };

        _context.StockMovements.Add(stockMovement);
        await _context.SaveChangesAsync();

        // Invalider le cache
        await _cacheService.RemoveAsync("products:all");

        // Publier un événement
        await _messageService.PublishAsync("stock.adjusted", new
        {
            ProductId = product.Id,
            ProductName = product.Name,
            OldQuantity = oldQuantity,
            NewQuantity = product.StockQuantity,
            Reason = adjustment.Reason,
            Timestamp = DateTime.UtcNow
        });

        // Vérifier si le stock est faible
        if (product.StockQuantity <= product.MinimumStock)
        {
            await _messageService.PublishAsync("stock.low", new
            {
                ProductId = product.Id,
                ProductName = product.Name,
                CurrentStock = product.StockQuantity,
                MinimumStock = product.MinimumStock,
                Timestamp = DateTime.UtcNow
            });
        }

        return NoContent();
    }
}

public class StockAdjustmentDto
{
    public int NewQuantity { get; set; }
    public string? Reason { get; set; }
}