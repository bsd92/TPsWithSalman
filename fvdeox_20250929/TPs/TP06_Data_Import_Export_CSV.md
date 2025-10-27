# TP06 : Data Import/Export - CSV
-------------------------------------

**Objectif:** Importer et exporter des données avec des fichiers CSV

**Durée:** 1 jour (7 heures)

**Ce que vous allez construire:** Un système complet d'import/export de produits et fournisseurs

**Prérequis:** TP01, TP02, TP03 complétés

-------------------------------------

## 1) Comprendre le format CSV

Dans cette section, on découvre le format CSV.

**Qu'est-ce que CSV?**
- CSV = Comma-Separated Values
- Format texte simple
- Une ligne = un enregistrement
- Première ligne = en-têtes (header)
- Valeurs séparées par virgule (ou point-virgule)

**Exemple products.csv:**
```csv
Name,SKU,Quantity,Price,Category
Laptop Dell,LAP-001,50,1299.99,Computers
Mouse Logitech,MOU-001,200,79.99,Accessories
```

**Problèmes courants:**
- Virgules dans les données → guillemets
- Guillemets dans les données → échapper \"
- Encodage → UTF-8 recommandé
- Formats de dates différents
- Nombres avec virgule vs point décimal

==> **Ce qu'on a appris:**
- CSV = format universel d'échange de données
- Simple mais nécessite gestion d'erreurs
- Excel, Google Sheets, bases de données supportent CSV
- Attention encodage et séparateurs

-------------------------------------

## 2) Créer des fichiers CSV de test

Dans cette section, on crée des données CSV pour tester.

Créez le dossier data:

```bash
cd ~/Projet_02
mkdir -p data
```

Créez suppliers.csv:

```bash
cat > data/suppliers.csv << 'EOF'
Name,ContactName,Email,Phone,City,Country
TechSupply Co,Jean Dupont,contact@techsupply.fr,0123456789,Paris,France
ElectroWorld,Marie Martin,info@electroworld.fr,0145678901,Lyon,France
GadgetPlus,Pierre Bernard,sales@gadgetplus.fr,0156789012,Marseille,France
ITDistrib,Sophie Dubois,contact@itdistrib.fr,0167890123,Toulouse,France
DataCorp,Luc Moreau,luc@datacorp.fr,0178901234,Bordeaux,France
EOF
```

Créez products.csv:

```bash
cat > data/products.csv << 'EOF'
Name,SKU,Description,SupplierId,Quantity,Price,ReorderLevel,Category
Laptop Dell XPS 15,LAP-DEL-001,15 inch high-performance laptop,1,50,1299.99,10,Computers
Laptop HP Pavilion,LAP-HP-001,14 inch business laptop,1,35,899.99,10,Computers
Mouse Logitech MX Master,MOU-LOG-001,Wireless ergonomic mouse,2,200,79.99,50,Accessories
Keyboard Mechanical RGB,KEY-MEC-001,Gaming mechanical keyboard with RGB,2,150,129.99,30,Accessories
Monitor Dell 27,MON-DEL-001,27 inch 4K monitor,3,75,399.99,20,Monitors
Monitor Samsung 24,MON-SAM-001,24 inch Full HD monitor,3,100,249.99,20,Monitors
Webcam Logitech C920,CAM-LOG-001,1080p HD webcam,2,80,89.99,20,Accessories
Headset HyperX Cloud,HEA-HYP-001,Gaming headset with mic,4,60,99.99,15,Accessories
SSD Samsung 1TB,SSD-SAM-001,NVMe SSD 1TB,5,120,129.99,30,Storage
HDD Seagate 2TB,HDD-SEA-001,External HDD 2TB,5,90,79.99,25,Storage
EOF
```

Vérifiez:

```bash
cat data/suppliers.csv
cat data/products.csv
wc -l data/*.csv
```

==> **Ce qu'on a appris:**
- Première ligne = noms de colonnes
- Données séparées par virgules
- Pas d'espaces autour des virgules
- SupplierId fait référence aux suppliers
- wc -l = compter les lignes

-------------------------------------

## 3) Installer CsvHelper dans .NET

Dans cette section, on ajoute la bibliothèque pour lire CSV.

Installez le package:

```bash
cd ~/Projet_02/services/product-api/ProductApi
dotnet add package CsvHelper --version 30.0.1
```

Créez le dossier DTOs/Import:

```bash
mkdir -p DTOs/Import
```

Créez SupplierCsvDto.cs:

```bash
cat > DTOs/Import/SupplierCsvDto.cs << 'EOF'
using CsvHelper.Configuration.Attributes;

namespace ProductApi.DTOs.Import;

public class SupplierCsvDto
{
    [Name("Name")]
    public string Name { get; set; } = string.Empty;

    [Name("ContactName")]
    public string? ContactName { get; set; }

    [Name("Email")]
    public string? Email { get; set; }

    [Name("Phone")]
    public string? Phone { get; set; }

    [Name("City")]
    public string? City { get; set; }

    [Name("Country")]
    public string Country { get; set; } = "France";
}
EOF
```

Créez ProductCsvDto.cs:

```bash
cat > DTOs/Import/ProductCsvDto.cs << 'EOF'
using CsvHelper.Configuration.Attributes;

namespace ProductApi.DTOs.Import;

public class ProductCsvDto
{
    [Name("Name")]
    public string Name { get; set; } = string.Empty;

    [Name("SKU")]
    public string Sku { get; set; } = string.Empty;

    [Name("Description")]
    public string? Description { get; set; }

    [Name("SupplierId")]
    public int? SupplierId { get; set; }

    [Name("Quantity")]
    public int Quantity { get; set; }

    [Name("Price")]
    public decimal Price { get; set; }

    [Name("ReorderLevel")]
    public int ReorderLevel { get; set; } = 10;

    [Name("Category")]
    public string? Category { get; set; }
}
EOF
```

==> **Ce qu'on a appris:**
- CsvHelper = bibliothèque populaire pour CSV en .NET
- [Name("...")] = mapper colonne CSV à propriété C#
- DTOs séparés pour import = validation différente
- Nullable types pour champs optionnels

-------------------------------------

## 4) Créer le service d'import

Dans cette section, on crée le service pour lire les CSV.

Créez ICsvImportService.cs:

```bash
cd ~/Projet_02/services/product-api/ProductApi

cat > Services/ICsvImportService.cs << 'EOF'
using ProductApi.DTOs.Import;

namespace ProductApi.Services;

public interface ICsvImportService
{
    Task<ImportResult<T>> ImportCsvAsync<T>(Stream fileStream);
}

public class ImportResult<T>
{
    public List<T> SuccessRecords { get; set; } = new();
    public List<ImportError> Errors { get; set; } = new();
    public int TotalRows { get; set; }
    public bool HasErrors => Errors.Any();
}

public class ImportError
{
    public int Row { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? RawData { get; set; }
}
EOF
```

Créez CsvImportService.cs:

```bash
cat > Services/CsvImportService.cs << 'EOF'
using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;

namespace ProductApi.Services;

public class CsvImportService : ICsvImportService
{
    private readonly ILogger<CsvImportService> _logger;

    public CsvImportService(ILogger<CsvImportService> logger)
    {
        _logger = logger;
    }

    public async Task<ImportResult<T>> ImportCsvAsync<T>(Stream fileStream)
    {
        var result = new ImportResult<T>();

        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            MissingFieldFound = null,
            BadDataFound = null,
            TrimOptions = TrimOptions.Trim
        };

        using var reader = new StreamReader(fileStream);
        using var csv = new CsvReader(reader, config);

        try
        {
            var records = new List<T>();
            var rowNumber = 1; // Header is row 0

            await csv.ReadAsync();
            csv.ReadHeader();

            while (await csv.ReadAsync())
            {
                rowNumber++;
                result.TotalRows++;

                try
                {
                    var record = csv.GetRecord<T>();
                    if (record != null)
                    {
                        records.Add(record);
                        result.SuccessRecords.Add(record);
                    }
                }
                catch (Exception ex)
                {
                    result.Errors.Add(new ImportError
                    {
                        Row = rowNumber,
                        Message = ex.Message,
                        RawData = csv.Parser.RawRecord
                    });
                    _logger.LogWarning("Error parsing row {Row}: {Message}", rowNumber, ex.Message);
                }
            }

            _logger.LogInformation(
                "Import completed: {Success} success, {Errors} errors out of {Total} total rows",
                result.SuccessRecords.Count,
                result.Errors.Count,
                result.TotalRows);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fatal error during CSV import");
            result.Errors.Add(new ImportError
            {
                Row = 0,
                Message = $"Fatal error: {ex.Message}"
            });
        }

        return result;
    }
}
EOF
```

Enregistrez le service dans Program.cs:

```bash
# Ajoutez cette ligne dans Program.cs après les autres services:
# builder.Services.AddScoped<ICsvImportService, CsvImportService>();
```

==> **Ce qu'on a appris:**
- CsvReader = lire CSV ligne par ligne
- CsvConfiguration = configurer parsing
- HasHeaderRecord = première ligne = en-têtes
- TrimOptions = enlever espaces
- GetRecord<T> = mapper ligne vers objet
- Gestion erreurs par ligne (continue si une ligne échoue)
- ImportResult = résultat avec succès et erreurs

-------------------------------------

## 5) Créer l'endpoint d'import

Dans cette section, on crée l'API pour uploader et importer CSV.

Créez ImportController.cs:

```bash
cd ~/Projet_02/services/product-api/ProductApi

cat > Controllers/ImportController.cs << 'EOF'
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductApi.Data;
using ProductApi.DTOs.Import;
using ProductApi.Models;
using ProductApi.Services;

namespace ProductApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ImportController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICsvImportService _csvService;
    private readonly ILogger<ImportController> _logger;

    public ImportController(
        AppDbContext context,
        ICsvImportService csvService,
        ILogger<ImportController> logger)
    {
        _context = context;
        _csvService = csvService;
        _logger = logger;
    }

    // POST: api/import/suppliers
    [HttpPost("suppliers")]
    public async Task<IActionResult> ImportSuppliers(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { message = "No file uploaded" });
        }

        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { message = "File must be a CSV" });
        }

        try
        {
            using var stream = file.OpenReadStream();
            var importResult = await _csvService.ImportCsvAsync<SupplierCsvDto>(stream);

            if (importResult.HasErrors)
            {
                _logger.LogWarning("Import has {Count} errors", importResult.Errors.Count);
            }

            // Convert DTOs to entities and save
            var successCount = 0;
            var errorCount = 0;

            foreach (var dto in importResult.SuccessRecords)
            {
                try
                {
                    // Check if supplier already exists by email
                    var exists = await _context.Suppliers
                        .AnyAsync(s => s.Email == dto.Email);

                    if (exists)
                    {
                        errorCount++;
                        continue;
                    }

                    var supplier = new Supplier
                    {
                        Name = dto.Name,
                        ContactName = dto.ContactName,
                        Email = dto.Email,
                        Phone = dto.Phone,
                        City = dto.City,
                        Country = dto.Country,
                        CreatedAt = DateTime.Now,
                        UpdatedAt = DateTime.Now
                    };

                    _context.Suppliers.Add(supplier);
                    successCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error saving supplier: {Name}", dto.Name);
                    errorCount++;
                }
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Import completed",
                totalRows = importResult.TotalRows,
                imported = successCount,
                skipped = errorCount,
                parseErrors = importResult.Errors.Count,
                errors = importResult.Errors
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing suppliers");
            return StatusCode(500, new { message = "Error importing file", error = ex.Message });
        }
    }

    // POST: api/import/products
    [HttpPost("products")]
    public async Task<IActionResult> ImportProducts(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { message = "No file uploaded" });
        }

        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { message = "File must be a CSV" });
        }

        try
        {
            using var stream = file.OpenReadStream();
            var importResult = await _csvService.ImportCsvAsync<ProductCsvDto>(stream);

            var successCount = 0;
            var errorCount = 0;

            foreach (var dto in importResult.SuccessRecords)
            {
                try
                {
                    // Check if product already exists by SKU
                    var exists = await _context.Products
                        .AnyAsync(p => p.Sku == dto.Sku);

                    if (exists)
                    {
                        errorCount++;
                        continue;
                    }

                    // Validate supplier exists if provided
                    if (dto.SupplierId.HasValue)
                    {
                        var supplierExists = await _context.Suppliers
                            .AnyAsync(s => s.Id == dto.SupplierId.Value);

                        if (!supplierExists)
                        {
                            _logger.LogWarning("Supplier {Id} not found for product {SKU}",
                                dto.SupplierId, dto.Sku);
                            errorCount++;
                            continue;
                        }
                    }

                    var product = new Product
                    {
                        Name = dto.Name,
                        Sku = dto.Sku,
                        Description = dto.Description,
                        SupplierId = dto.SupplierId,
                        Quantity = dto.Quantity,
                        Price = dto.Price,
                        ReorderLevel = dto.ReorderLevel,
                        Category = dto.Category,
                        IsActive = true,
                        CreatedAt = DateTime.Now,
                        UpdatedAt = DateTime.Now
                    };

                    _context.Products.Add(product);
                    successCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error saving product: {SKU}", dto.Sku);
                    errorCount++;
                }
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Import completed",
                totalRows = importResult.TotalRows,
                imported = successCount,
                skipped = errorCount,
                parseErrors = importResult.Errors.Count,
                errors = importResult.Errors
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing products");
            return StatusCode(500, new { message = "Error importing file", error = ex.Message });
        }
    }
}
EOF
```

Mettez à jour Program.cs:

```bash
cat > Program.cs << 'EOF'
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using ProductApi.Data;
using ProductApi.Messaging;
using ProductApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure PostgreSQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

// Configure Redis
var redisConnection = builder.Configuration["Redis:ConnectionString"] ?? "localhost:6379";
builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(redisConnection));
builder.Services.AddScoped<ICacheService, RedisCacheService>();

// Configure RabbitMQ
var rabbitConfig = new RabbitMQConfig
{
    Host = builder.Configuration["RabbitMQ:Host"] ?? "localhost",
    Username = builder.Configuration["RabbitMQ:Username"] ?? "admin",
    Password = builder.Configuration["RabbitMQ:Password"] ?? "secret",
    Port = int.Parse(builder.Configuration["RabbitMQ:Port"] ?? "5672")
};
builder.Services.AddSingleton(rabbitConfig);
builder.Services.AddSingleton<IMessagePublisher, RabbitMQPublisher>();

// Configure CSV Import
builder.Services.AddScoped<ICsvImportService, CsvImportService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();

app.Run();
EOF
```

==> **Ce qu'on a appris:**
- IFormFile = fichier uploadé via HTTP
- OpenReadStream() = ouvrir le fichier en lecture
- Valider existence avant insérer (email, SKU)
- Valider clés étrangères (SupplierId)
- Transaction implicite avec SaveChangesAsync
- Retourner statistiques détaillées (imported, skipped, errors)

-------------------------------------

## 6) Tester l'import

Dans cette section, on teste l'upload et l'import de CSV.

Reconstruisez l'API:

```bash
cd ~/Projet_02
docker compose up -d --build product-api
```

Attendez 10 secondes puis testez:

```bash
# Import suppliers
curl -X POST http://localhost:5000/api/import/suppliers \
  -F "file=@data/suppliers.csv"

# Vérifiez
curl http://localhost:5000/api/suppliers

# Import products
curl -X POST http://localhost:5000/api/import/products \
  -F "file=@data/products.csv"

# Vérifiez
curl http://localhost:5000/api/products?pageSize=20
```

Testez avec Swagger:

```bash
echo "http://localhost:5000/swagger"
# Allez sur POST /api/import/suppliers
# Uploadez data/suppliers.csv
# Puis POST /api/import/products
# Uploadez data/products.csv
```

Créez test-import.sh:

```bash
cd ~/Projet_02/scripts
cat > test-import.sh << 'EOF'
#!/bin/bash

API_URL="http://localhost:5000/api/import"
DATA_DIR="../data"

echo "=========================================="
echo "Testing CSV Import"
echo "=========================================="

echo -e "\n1. Importing suppliers..."
curl -X POST "$API_URL/suppliers" \
  -F "file=@$DATA_DIR/suppliers.csv" | jq '.'

echo -e "\n2. Importing products..."
curl -X POST "$API_URL/products" \
  -F "file=@$DATA_DIR/products.csv" | jq '.'

echo -e "\n=========================================="
echo "Import completed!"
echo "=========================================="
EOF

chmod +x test-import.sh
```

Exécutez:

```bash
cd ~/Projet_02/scripts
./test-import.sh
```

==> **Ce qu'on a appris:**
- `-F "file=@path"` = upload fichier avec curl
- Import retourne statistiques détaillées
- Vérifier données importées avec GET
- Swagger UI = interface facile pour tester uploads
- jq = formater réponses JSON

-------------------------------------

## 7) Créer le service d'export

Dans cette section, on crée l'export vers CSV.

Créez ICsvExportService.cs:

```bash
cd ~/Projet_02/services/product-api/ProductApi

cat > Services/ICsvExportService.cs << 'EOF'
namespace ProductApi.Services;

public interface ICsvExportService
{
    Task<byte[]> ExportToCsvAsync<T>(IEnumerable<T> records);
}
EOF
```

Créez CsvExportService.cs:

```bash
cat > Services/CsvExportService.cs << 'EOF'
using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;

namespace ProductApi.Services;

public class CsvExportService : ICsvExportService
{
    private readonly ILogger<CsvExportService> _logger;

    public CsvExportService(ILogger<CsvExportService> logger)
    {
        _logger = logger;
    }

    public async Task<byte[]> ExportToCsvAsync<T>(IEnumerable<T> records)
    {
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            TrimOptions = TrimOptions.Trim
        };

        using var memoryStream = new MemoryStream();
        using var streamWriter = new StreamWriter(memoryStream, Encoding.UTF8);
        using var csvWriter = new CsvWriter(streamWriter, config);

        await csvWriter.WriteRecordsAsync(records);
        await streamWriter.FlushAsync();

        var bytes = memoryStream.ToArray();
        _logger.LogInformation("Exported {Count} records to CSV ({Size} bytes)",
            records.Count(), bytes.Length);

        return bytes;
    }
}
EOF
```

Créez les DTOs d'export:

```bash
mkdir -p DTOs/Export

cat > DTOs/Export/SupplierExportDto.cs << 'EOF'
namespace ProductApi.DTOs.Export;

public class SupplierExportDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ContactName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? City { get; set; }
    public string Country { get; set; } = "France";
}
EOF

cat > DTOs/Export/ProductExportDto.cs << 'EOF'
namespace ProductApi.DTOs.Export;

public class ProductExportDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? SupplierId { get; set; }
    public string? SupplierName { get; set; }
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public int ReorderLevel { get; set; }
    public string? Category { get; set; }
    public bool IsActive { get; set; }
}
EOF
```

Enregistrez le service dans Program.cs:

```bash
# Ajoutez:
# builder.Services.AddScoped<ICsvExportService, CsvExportService>();
```

==> **Ce qu'on a appris:**
- WriteRecordsAsync = écrire collection vers CSV
- MemoryStream = écrire en mémoire
- byte[] = retourner fichier en bytes
- DTOs d'export = choisir colonnes à exporter
- Encoder UTF-8 = caractères spéciaux corrects

-------------------------------------

## 8) Créer l'endpoint d'export

Dans cette section, on crée l'API pour télécharger CSV.

Créez ExportController.cs:

```bash
cd ~/Projet_02/services/product-api/ProductApi

cat > Controllers/ExportController.cs << 'EOF'
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductApi.Data;
using ProductApi.DTOs.Export;
using ProductApi.Services;

namespace ProductApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ExportController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICsvExportService _csvService;
    private readonly ILogger<ExportController> _logger;

    public ExportController(
        AppDbContext context,
        ICsvExportService csvService,
        ILogger<ExportController> logger)
    {
        _context = context;
        _csvService = csvService;
        _logger = logger;
    }

    // GET: api/export/suppliers
    [HttpGet("suppliers")]
    public async Task<IActionResult> ExportSuppliers()
    {
        try
        {
            var suppliers = await _context.Suppliers
                .Select(s => new SupplierExportDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    ContactName = s.ContactName,
                    Email = s.Email,
                    Phone = s.Phone,
                    City = s.City,
                    Country = s.Country
                })
                .ToListAsync();

            var csvBytes = await _csvService.ExportToCsvAsync(suppliers);

            var fileName = $"suppliers_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

            return File(csvBytes, "text/csv", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting suppliers");
            return StatusCode(500, new { message = "Error exporting data" });
        }
    }

    // GET: api/export/products
    [HttpGet("products")]
    public async Task<IActionResult> ExportProducts(
        [FromQuery] string? category = null,
        [FromQuery] bool? isActive = null)
    {
        try
        {
            var query = _context.Products.AsQueryable();

            if (!string.IsNullOrEmpty(category))
            {
                query = query.Where(p => p.Category == category);
            }

            if (isActive.HasValue)
            {
                query = query.Where(p => p.IsActive == isActive.Value);
            }

            var products = await query
                .Include(p => p.Supplier)
                .Select(p => new ProductExportDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    SKU = p.Sku,
                    Description = p.Description,
                    SupplierId = p.SupplierId,
                    SupplierName = p.Supplier != null ? p.Supplier.Name : null,
                    Quantity = p.Quantity,
                    Price = p.Price,
                    ReorderLevel = p.ReorderLevel,
                    Category = p.Category,
                    IsActive = p.IsActive
                })
                .ToListAsync();

            var csvBytes = await _csvService.ExportToCsvAsync(products);

            var fileName = $"products_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
            if (!string.IsNullOrEmpty(category))
            {
                fileName = $"products_{category}_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
            }

            return File(csvBytes, "text/csv", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting products");
            return StatusCode(500, new { message = "Error exporting data" });
        }
    }

    // GET: api/export/products/low-stock
    [HttpGet("products/low-stock")]
    public async Task<IActionResult> ExportLowStockProducts()
    {
        try
        {
            var products = await _context.Products
                .Include(p => p.Supplier)
                .Where(p => p.Quantity <= p.ReorderLevel)
                .Select(p => new ProductExportDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    SKU = p.Sku,
                    Description = p.Description,
                    SupplierId = p.SupplierId,
                    SupplierName = p.Supplier != null ? p.Supplier.Name : null,
                    Quantity = p.Quantity,
                    Price = p.Price,
                    ReorderLevel = p.ReorderLevel,
                    Category = p.Category,
                    IsActive = p.IsActive
                })
                .ToListAsync();

            var csvBytes = await _csvService.ExportToCsvAsync(products);
            var fileName = $"products_low_stock_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

            return File(csvBytes, "text/csv", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting low stock products");
            return StatusCode(500, new { message = "Error exporting data" });
        }
    }
}
EOF
```

Mettez à jour Program.cs:

```bash
# Remplacez la section services CSV par:
# builder.Services.AddScoped<ICsvImportService, CsvImportService>();
# builder.Services.AddScoped<ICsvExportService, CsvExportService>();
```

==> **Ce qu'on a appris:**
- File() = retourner fichier téléchargeable
- "text/csv" = Content-Type HTTP
- Nom fichier avec timestamp = unique
- Filtres query params = exports personnalisés
- Select() = projeter vers DTO export
- Include() pour relations (SupplierName)

-------------------------------------

## 9) Tester l'export

Dans cette section, on télécharge les CSV exportés.

Redémarrez l'API:

```bash
cd ~/Projet_02
docker compose restart product-api
```

Testez les exports:

```bash
# Export all suppliers
curl http://localhost:5000/api/export/suppliers -o exports/suppliers.csv

# Export all products
curl http://localhost:5000/api/export/products -o exports/products.csv

# Export by category
curl "http://localhost:5000/api/export/products?category=Computers" -o exports/products_computers.csv

# Export only active products
curl "http://localhost:5000/api/export/products?isActive=true" -o exports/products_active.csv

# Export low stock
curl http://localhost:5000/api/export/products/low-stock -o exports/products_low_stock.csv
```

Créez export directory et script:

```bash
cd ~/Projet_02
mkdir -p exports

cat > scripts/test-export.sh << 'EOF'
#!/bin/bash

API_URL="http://localhost:5000/api/export"
EXPORT_DIR="../exports"

mkdir -p "$EXPORT_DIR"

echo "=========================================="
echo "Testing CSV Export"
echo "=========================================="

echo -e "\n1. Exporting suppliers..."
curl -s "$API_URL/suppliers" -o "$EXPORT_DIR/suppliers.csv"
echo "Saved to: $EXPORT_DIR/suppliers.csv"

echo -e "\n2. Exporting all products..."
curl -s "$API_URL/products" -o "$EXPORT_DIR/products.csv"
echo "Saved to: $EXPORT_DIR/products.csv"

echo -e "\n3. Exporting products by category (Computers)..."
curl -s "$API_URL/products?category=Computers" -o "$EXPORT_DIR/products_computers.csv"
echo "Saved to: $EXPORT_DIR/products_computers.csv"

echo -e "\n4. Exporting low stock products..."
curl -s "$API_URL/products/low-stock" -o "$EXPORT_DIR/products_low_stock.csv"
echo "Saved to: $EXPORT_DIR/products_low_stock.csv"

echo -e "\n=========================================="
echo "Exports completed!"
echo "=========================================="
echo -e "\nFiles created:"
ls -lh "$EXPORT_DIR/"
EOF

chmod +x scripts/test-export.sh
```

Exécutez:

```bash
cd ~/Projet_02/scripts
./test-export.sh
```

Vérifiez les fichiers:

```bash
cd ~/Projet_02/exports
head -5 suppliers.csv
head -5 products.csv
wc -l *.csv
```

==> **Ce qu'on a appris:**
- `-o filename` = sauvegarder output dans fichier
- Exports avec filtres = reports personnalisés
- head = voir premières lignes
- wc -l = compter lignes
- Excel/LibreOffice peuvent ouvrir ces CSV

-------------------------------------

## 10) Validation et rapport d'erreurs

Dans cette section, on améliore la validation et les rapports.

Créez ValidationHelper.cs:

```bash
cd ~/Projet_02/services/product-api/ProductApi/Services

cat > ValidationHelper.cs << 'EOF'
using System.ComponentModel.DataAnnotations;

namespace ProductApi.Services;

public static class ValidationHelper
{
    public static List<ValidationResult> Validate<T>(T obj)
    {
        var results = new List<ValidationResult>();
        var context = new ValidationContext(obj, null, null);
        Validator.TryValidateObject(obj, context, results, true);
        return results;
    }

    public static bool IsValid<T>(T obj, out List<ValidationResult> errors)
    {
        errors = Validate(obj);
        return !errors.Any();
    }
}
EOF
```

Ajoutez validation dans Import DTOs:

```bash
cd ~/Projet_02/services/product-api/ProductApi

cat > DTOs/Import/ProductCsvDto.cs << 'EOF'
using System.ComponentModel.DataAnnotations;
using CsvHelper.Configuration.Attributes;

namespace ProductApi.DTOs.Import;

public class ProductCsvDto
{
    [Required]
    [StringLength(255, MinimumLength = 3)]
    [Name("Name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Name("SKU")]
    public string Sku { get; set; } = string.Empty;

    [StringLength(1000)]
    [Name("Description")]
    public string? Description { get; set; }

    [Name("SupplierId")]
    public int? SupplierId { get; set; }

    [Range(0, int.MaxValue)]
    [Name("Quantity")]
    public int Quantity { get; set; }

    [Range(0.01, double.MaxValue)]
    [Name("Price")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue)]
    [Name("ReorderLevel")]
    public int ReorderLevel { get; set; } = 10;

    [StringLength(100)]
    [Name("Category")]
    public string? Category { get; set; }
}
EOF
```

Créez import-report.sh pour générer rapport:

```bash
cd ~/Projet_02/scripts
cat > import-report.sh << 'EOF'
#!/bin/bash

API_URL="http://localhost:5000/api/import"
DATA_DIR="../data"

echo "=========================================="
echo "CSV Import Report"
echo "=========================================="
echo "Date: $(date)"
echo ""

# Import suppliers
echo "Importing suppliers..."
RESULT=$(curl -s -X POST "$API_URL/suppliers" -F "file=@$DATA_DIR/suppliers.csv")
echo "$RESULT" | jq '.'

IMPORTED=$(echo "$RESULT" | jq '.imported')
SKIPPED=$(echo "$RESULT" | jq '.skipped')
ERRORS=$(echo "$RESULT" | jq '.parseErrors')

echo ""
echo "Suppliers Summary:"
echo "  ✅ Imported: $IMPORTED"
echo "  ⏭️  Skipped:  $SKIPPED"
echo "  ❌ Errors:   $ERRORS"

# Import products
echo ""
echo "Importing products..."
RESULT=$(curl -s -X POST "$API_URL/products" -F "file=@$DATA_DIR/products.csv")
echo "$RESULT" | jq '.'

IMPORTED=$(echo "$RESULT" | jq '.imported')
SKIPPED=$(echo "$RESULT" | jq '.skipped')
ERRORS=$(echo "$RESULT" | jq '.parseErrors')

echo ""
echo "Products Summary:"
echo "  ✅ Imported: $IMPORTED"
echo "  ⏭️  Skipped:  $SKIPPED"
echo "  ❌ Errors:   $ERRORS"

echo ""
echo "=========================================="
echo "Import Report Completed"
echo "=========================================="
EOF

chmod +x import-report.sh
```

==> **Ce qu'on a appris:**
- Data Annotations = valider avant importer
- ValidationContext = contexte de validation
- ValidationResult = détails erreurs
- Rapports détaillés = traçabilité
- jq = extraire données JSON pour rapports

-------------------------------------

## Résumé des commandes essentielles

Import/Export:
```bash
# Import CSV
curl -X POST http://localhost:5000/api/import/suppliers \
  -F "file=@data/suppliers.csv"

# Export CSV
curl http://localhost:5000/api/export/suppliers -o output.csv

# Export filtré
curl "http://localhost:5000/api/export/products?category=Computers" -o output.csv
```

CSV tools:
```bash
# Voir premières lignes
head -10 file.csv

# Compter lignes
wc -l file.csv

# Voir colonnes
head -1 file.csv

# Chercher dans CSV
grep "pattern" file.csv

# Convertir Excel vers CSV (avec LibreOffice)
libreoffice --headless --convert-to csv file.xlsx
```

-------------------------------------

## Conclusion

Vous maîtrisez maintenant:
- ✅ Format CSV et ses particularités
- ✅ CsvHelper pour .NET
- ✅ Import de données avec validation
- ✅ Export de données avec filtres
- ✅ Upload de fichiers via API
- ✅ Téléchargement de fichiers
- ✅ Gestion d'erreurs par ligne
- ✅ Rapports d'import détaillés
- ✅ DTOs séparés pour import/export

**Félicitations!** Vous avez terminé les 6 TPs de base!

**Suite recommandée:**
- TP07: JWT & Sécurité
- TP08: Jenkins CI/CD
- TP09: Kubernetes
- TP10: Terraform

**Votre projet maintenant:**
```
Projet_02/
├── docker-compose.yml
├── data/
│   ├── suppliers.csv
│   └── products.csv
├── exports/
│   ├── suppliers.csv
│   ├── products.csv
│   └── products_low_stock.csv
├── services/
│   ├── inventory-api/
│   ├── product-api/
│   │   └── ProductApi/
│   │       ├── Controllers/
│   │       │   ├── ImportController.cs
│   │       │   └── ExportController.cs
│   │       ├── Services/
│   │       │   ├── ICsvImportService.cs
│   │       │   ├── CsvImportService.cs
│   │       │   ├── ICsvExportService.cs
│   │       │   └── CsvExportService.cs
│   │       └── DTOs/
│   │           ├── Import/
│   │           └── Export/
│   └── stock-notification-service/
└── scripts/
    ├── test-import.sh
    ├── test-export.sh
    └── import-report.sh
```
