using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductApi.Data;
using ProductApi.Models;
using ProductApi.Messaging;
using ProductApi.Services;

namespace ProductApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IMessagePublisher _publisher;
    private readonly ILogger<ProductsController> _logger;
    private readonly ICacheService _cache;

    public ProductsController(
        AppDbContext context,
        IMessagePublisher publisher,
        ILogger<ProductsController> logger,
        ICacheService cache)
    {
        _context = context;
        _publisher = publisher;
        _logger = logger;
        _cache = cache;
    }

    // GET: api/products
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Product>>> GetProducts(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var cacheKey = $"products:page:{page}:size:{pageSize}";
        var cachedProducts = await _cache.GetAsync<List<Product>>(cacheKey);

        if (cachedProducts != null && cachedProducts.Any())
        {
            _logger.LogInformation("Returned products from cache for key: {Key}", cacheKey);
            return Ok(cachedProducts);
        }

        var products = await _context.Products
            .Include(p => p.Supplier)
            .OrderBy(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        await _cache.SetAsync(cacheKey, products, TimeSpan.FromMinutes(5));
        _logger.LogInformation("Cached products for key: {Key}", cacheKey);

        return Ok(products);
    }

    // GET: api/products/5
    [HttpGet("{id}")]
    public async Task<ActionResult<Product>> GetProduct(int id)
    {
        var cacheKey = $"product:{id}";
        var cachedProduct = await _cache.GetAsync<Product>(cacheKey);

        if (cachedProduct != null)
        {
            _logger.LogInformation("Returned product from cache for key: {Key}", cacheKey);
            return Ok(cachedProduct);
        }

        var product = await _context.Products
            .Include(p => p.Supplier)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
        {
            return NotFound();
        }

        await _cache.SetAsync(cacheKey, product, TimeSpan.FromMinutes(5));
        _logger.LogInformation("Cached product for key: {Key}", cacheKey);

        return Ok(product);
    }

    // POST: api/products
    [HttpPost]
    public async Task<ActionResult<Product>> CreateProduct(Product product)
    {
        product.CreatedAt = DateTime.UtcNow;
        product.UpdatedAt = DateTime.UtcNow;

        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Invalidate related cache
        await _cache.RemoveByPrefixAsync("products:page");

        _publisher.PublishProductCreated(product.Id, product.Name);

        return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, product);
    }

    // PUT: api/products/5
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateProduct(int id, Product product)
    {
        if (id != product.Id)
        {
            return BadRequest();
        }

        var existingProduct = await _context.Products.FindAsync(id);
        if (existingProduct == null)
        {
            return NotFound();
        }

        var oldQuantity = existingProduct.Quantity;

        existingProduct.Name = product.Name;
        existingProduct.Sku = product.Sku;
        existingProduct.Description = product.Description;
        existingProduct.SupplierId = product.SupplierId;
        existingProduct.Quantity = product.Quantity;
        existingProduct.Price = product.Price;
        existingProduct.ReorderLevel = product.ReorderLevel;
        existingProduct.Category = product.Category;
        existingProduct.IsActive = product.IsActive;
        existingProduct.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Invalidate cache
        await _cache.RemoveAsync($"product:{id}");
        await _cache.RemoveByPrefixAsync("products:page");

        if (oldQuantity != product.Quantity)
        {
            _publisher.PublishStockChanged(product.Id, oldQuantity, product.Quantity);
        }

        return NoContent();
    }

    // DELETE: api/products/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product == null)
        {
            return NotFound();
        }

        var productName = product.Name;

        _context.Products.Remove(product);
        await _context.SaveChangesAsync();

        // Invalidate cache
        await _cache.RemoveAsync($"product:{id}");
        await _cache.RemoveByPrefixAsync("products:page");

        _publisher.PublishProductDeleted(product.Id, productName);

        return NoContent();
    }
}
