using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StockManagement.API.Data;
using StockManagement.API.Models;
using StockManagement.API.Services;

namespace StockManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SuppliersController : ControllerBase
{
    private readonly StockContext _context;
    private readonly ICacheService _cacheService;
    private readonly IMessageService _messageService;

    public SuppliersController(StockContext context, ICacheService cacheService, IMessageService messageService)
    {
        _context = context;
        _cacheService = cacheService;
        _messageService = messageService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Supplier>>> GetSuppliers()
    {
        var suppliers = await _context.Suppliers
            .Where(s => s.IsActive)
            .ToListAsync();

        return Ok(suppliers);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Supplier>> GetSupplier(int id)
    {
        var supplier = await _context.Suppliers
            .Include(s => s.Products.Where(p => p.IsActive))
            .FirstOrDefaultAsync(s => s.Id == id && s.IsActive);

        if (supplier == null)
        {
            return NotFound();
        }

        return Ok(supplier);
    }

    [HttpPost]
    public async Task<ActionResult<Supplier>> CreateSupplier(Supplier supplier)
    {
        supplier.CreatedAt = DateTime.UtcNow;
        supplier.UpdatedAt = DateTime.UtcNow;

        _context.Suppliers.Add(supplier);
        await _context.SaveChangesAsync();

        await _messageService.PublishAsync("supplier.created", new { SupplierId = supplier.Id, Name = supplier.Name });

        return CreatedAtAction(nameof(GetSupplier), new { id = supplier.Id }, supplier);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateSupplier(int id, Supplier supplier)
    {
        if (id != supplier.Id)
        {
            return BadRequest();
        }

        var existingSupplier = await _context.Suppliers.FindAsync(id);
        if (existingSupplier == null || !existingSupplier.IsActive)
        {
            return NotFound();
        }

        existingSupplier.Name = supplier.Name;
        existingSupplier.ContactEmail = supplier.ContactEmail;
        existingSupplier.ContactPhone = supplier.ContactPhone;
        existingSupplier.Address = supplier.Address;
        existingSupplier.City = supplier.City;
        existingSupplier.PostalCode = supplier.PostalCode;
        existingSupplier.Country = supplier.Country;
        existingSupplier.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        await _messageService.PublishAsync("supplier.updated", new { SupplierId = supplier.Id, Name = supplier.Name });

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteSupplier(int id)
    {
        var supplier = await _context.Suppliers.FindAsync(id);
        if (supplier == null)
        {
            return NotFound();
        }

        // Soft delete
        supplier.IsActive = false;
        supplier.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        await _messageService.PublishAsync("supplier.deleted", new { SupplierId = supplier.Id, Name = supplier.Name });

        return NoContent();
    }
}