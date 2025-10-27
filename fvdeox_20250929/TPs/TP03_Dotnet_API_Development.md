# TP03 : .NET API Development
-------------------------------------

**Objectif:** Créer une API REST complète avec .NET 8 et Entity Framework

**Durée:** 1 jour (7 heures)

**Ce que vous allez construire:** Une API REST pour gérer les produits avec base de données PostgreSQL

**Prérequis:** TP01 et TP02 complétés

-------------------------------------

## 1) Vérifier .NET SDK

Dans cette section, on vérifie que .NET est installé.

Tapez ces commandes:

```bash
dotnet --version
dotnet --list-sdks
```

Si pas installé, installez .NET 8 SDK:

```bash
# Télécharger et installer .NET 8 SDK (Ubuntu/Debian)
wget https://dot.net/v1/dotnet-install.sh -O dotnet-install.sh
chmod +x dotnet-install.sh
./dotnet-install.sh --channel 8.0

# Ajouter au PATH (ajouter à ~/.bashrc ou ~/.zshrc)
export DOTNET_ROOT=$HOME/.dotnet
export PATH=$PATH:$DOTNET_ROOT:$DOTNET_ROOT/tools

# Recharger la configuration
source ~/.bashrc  # ou source ~/.zshrc

# Vérifier l'installation
dotnet --version
```

==> **Ce qu'on a appris:**
- .NET SDK version doit être 8.0+
- `dotnet` est l'outil CLI pour créer des projets
- SDK = Software Development Kit
- dotnet-install.sh = script d'installation officiel Microsoft

-------------------------------------

## 2) Créer le projet API

Dans cette section, on crée un nouveau projet Web API.

Allez dans le projet:

```bash
cd ~/Projet_02/services
mkdir product-api
cd product-api
```

Créez le projet:

```bash
dotnet new webapi -n ProductApi --no-https
cd ProductApi
```

Vérifiez la structure:

```bash
ls -la
```

Lancez l'API:

```bash
dotnet run
```

Testez dans un autre terminal:

```bash
curl http://localhost:5000/weatherforecast
```

Arrêtez avec Ctrl+C.

==> **Ce qu'on a appris:**
- `dotnet new webapi` crée un projet API
- `-n` spécifie le nom
- `--no-https` désactive HTTPS (pour dev)
- `dotnet run` lance l'application
- Port par défaut: 5000

-------------------------------------

## 3) Installer Entity Framework et packages

Dans cette section, on ajoute les dépendances nécessaires.

Installez les packages:

```bash
cd ~/Projet_02/services/product-api/ProductApi

dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL --version 8.0.0
dotnet add package Microsoft.EntityFrameworkCore.Design --version 8.0.0
dotnet add package Microsoft.EntityFrameworkCore.Tools --version 8.0.0
```

Vérifiez:

```bash
cat ProductApi.csproj
```

==> **Ce qu'on a appris:**
- `dotnet add package` ajoute une dépendance NuGet
- Npgsql = driver PostgreSQL pour .NET
- EntityFrameworkCore = ORM (Object-Relational Mapper)
- Design + Tools = pour les migrations

-------------------------------------

## 4) Créer les modèles (Models)

Dans cette section, on crée les classes C# qui représentent les tables.

Créez le dossier Models:

```bash
cd ~/Projet_02/services/product-api/ProductApi
mkdir Models
```

Créez Product.cs:

```bash
cat > Models/Product.cs << 'EOF'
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
    public Supplier? Supplier { get; set; }
}
EOF
```

Créez Supplier.cs:

```bash
cat > Models/Supplier.cs << 'EOF'
namespace ProductApi.Models;

public class Supplier
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ContactName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string Country { get; set; } = "France";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    // Navigation property
    public ICollection<Product> Products { get; set; } = new List<Product>();
}
EOF
```

==> **Ce qu'on a appris:**
- Les modèles sont des classes C# (POCOs)
- `{ get; set; }` = propriétés auto-implémentées
- `?` = valeur nullable (peut être NULL)
- `= string.Empty` = valeur par défaut
- Navigation properties = relations entre tables
- ICollection = liste de relations (1-N)

-------------------------------------

## 5) Créer le DbContext

Dans cette section, on configure Entity Framework pour se connecter à PostgreSQL.

Créez le dossier Data:

```bash
cd ~/Projet_02/services/product-api/ProductApi
mkdir Data
```

Créez AppDbContext.cs:

```bash
cat > Data/AppDbContext.cs << 'EOF'
using Microsoft.EntityFrameworkCore;
using ProductApi.Models;

namespace ProductApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Product> Products { get; set; }
    public DbSet<Supplier> Suppliers { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure Product table
        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("products_v2");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name).HasColumnName("name").IsRequired();
            entity.Property(e => e.Sku).HasColumnName("sku").IsRequired();
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.SupplierId).HasColumnName("supplier_id");
            entity.Property(e => e.Quantity).HasColumnName("quantity");
            entity.Property(e => e.Price).HasColumnName("price").HasColumnType("decimal(10,2)");
            entity.Property(e => e.ReorderLevel).HasColumnName("reorder_level");
            entity.Property(e => e.Category).HasColumnName("category");
            entity.Property(e => e.IsActive).HasColumnName("is_active");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");

            // Relation avec Supplier
            entity.HasOne(p => p.Supplier)
                  .WithMany(s => s.Products)
                  .HasForeignKey(p => p.SupplierId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure Supplier table
        modelBuilder.Entity<Supplier>(entity =>
        {
            entity.ToTable("suppliers");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name).HasColumnName("name").IsRequired();
            entity.Property(e => e.ContactName).HasColumnName("contact_name");
            entity.Property(e => e.Email).HasColumnName("email");
            entity.Property(e => e.Phone).HasColumnName("phone");
            entity.Property(e => e.Address).HasColumnName("address");
            entity.Property(e => e.City).HasColumnName("city");
            entity.Property(e => e.Country).HasColumnName("country");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        });
    }
}
EOF
```

==> **Ce qu'on a appris:**
- DbContext = pont entre C# et base de données
- DbSet<T> = collection représentant une table
- OnModelCreating = configuration du mapping
- ToTable = nom de la table dans la DB
- HasColumnName = mapper propriété C# à colonne SQL
- HasOne/WithMany = définir relations 1-N
- DeleteBehavior.SetNull = ON DELETE SET NULL

-------------------------------------

## 6) Configurer la connexion PostgreSQL

Dans cette section, on configure la chaîne de connexion.

Créez appsettings.json:

```bash
cd ~/Projet_02/services/product-api/ProductApi

cat > appsettings.json << 'EOF'
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "DefaultConnection": "Host=postgres;Port=5432;Database=stockdb;Username=admin;Password=secret123"
  }
}
EOF
```

Modifiez Program.cs:

```bash
cat > Program.cs << 'EOF'
using Microsoft.EntityFrameworkCore;
using ProductApi.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure PostgreSQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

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
- appsettings.json = configuration de l'app
- ConnectionStrings = chaîne de connexion DB
- Host=postgres = nom du service dans docker-compose
- AddDbContext = enregistrer DbContext dans DI
- UseNpgsql = utiliser PostgreSQL

-------------------------------------

## 7) Créer le Controller

Dans cette section, on crée les endpoints de l'API.

Supprimez le controller par défaut:

```bash
cd ~/Projet_02/services/product-api/ProductApi
rm Controllers/WeatherForecastController.cs
rm WeatherForecast.cs
```

Créez ProductsController.cs:

```bash
cat > Controllers/ProductsController.cs << 'EOF'
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductApi.Data;
using ProductApi.Models;

namespace ProductApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(AppDbContext context, ILogger<ProductsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // GET: api/products
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Product>>> GetProducts(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? category = null)
    {
        try
        {
            var query = _context.Products.Include(p => p.Supplier).AsQueryable();

            if (!string.IsNullOrEmpty(category))
            {
                query = query.Where(p => p.Category == category);
            }

            var products = await query
                .OrderBy(p => p.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(products);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting products");
            return StatusCode(500, "Internal server error");
        }
    }

    // GET: api/products/5
    [HttpGet("{id}")]
    public async Task<ActionResult<Product>> GetProduct(int id)
    {
        try
        {
            var product = await _context.Products
                .Include(p => p.Supplier)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound(new { message = $"Product with id {id} not found" });
            }

            return Ok(product);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting product {Id}", id);
            return StatusCode(500, "Internal server error");
        }
    }

    // POST: api/products
    [HttpPost]
    public async Task<ActionResult<Product>> CreateProduct(Product product)
    {
        try
        {
            product.CreatedAt = DateTime.Now;
            product.UpdatedAt = DateTime.Now;

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, product);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating product");
            return StatusCode(500, "Internal server error");
        }
    }

    // PUT: api/products/5
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateProduct(int id, Product product)
    {
        if (id != product.Id)
        {
            return BadRequest(new { message = "Id mismatch" });
        }

        try
        {
            var existingProduct = await _context.Products.FindAsync(id);
            if (existingProduct == null)
            {
                return NotFound(new { message = $"Product with id {id} not found" });
            }

            existingProduct.Name = product.Name;
            existingProduct.Sku = product.Sku;
            existingProduct.Description = product.Description;
            existingProduct.SupplierId = product.SupplierId;
            existingProduct.Quantity = product.Quantity;
            existingProduct.Price = product.Price;
            existingProduct.ReorderLevel = product.ReorderLevel;
            existingProduct.Category = product.Category;
            existingProduct.IsActive = product.IsActive;
            existingProduct.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating product {Id}", id);
            return StatusCode(500, "Internal server error");
        }
    }

    // DELETE: api/products/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        try
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound(new { message = $"Product with id {id} not found" });
            }

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting product {Id}", id);
            return StatusCode(500, "Internal server error");
        }
    }

    // GET: api/products/low-stock
    [HttpGet("low-stock")]
    public async Task<ActionResult<IEnumerable<Product>>> GetLowStockProducts()
    {
        try
        {
            var products = await _context.Products
                .Include(p => p.Supplier)
                .Where(p => p.Quantity <= p.ReorderLevel)
                .OrderBy(p => p.Quantity)
                .ToListAsync();

            return Ok(products);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting low stock products");
            return StatusCode(500, "Internal server error");
        }
    }
}
EOF
```

==> **Ce qu'on a appris:**
- [ApiController] = active validation automatique
- [Route("api/[controller]")] = définit la route
- [HttpGet], [HttpPost], etc. = verbes HTTP
- async/await = opérations asynchrones
- ActionResult<T> = retourne résultat avec status code
- Include() = charger relations (eager loading)
- FirstOrDefaultAsync = récupérer une seule entité
- ToListAsync = exécuter requête et retourner liste
- SaveChangesAsync = persister changements en DB
- CreatedAtAction = retourne 201 Created avec Location
- NoContent = retourne 204 No Content

-------------------------------------

## 8) Créer le Dockerfile

Dans cette section, on containerise l'API .NET.

Créez le Dockerfile:

```bash
cd ~/Projet_02/services/product-api/ProductApi

cat > Dockerfile << 'EOF'
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj and restore
COPY ProductApi.csproj .
RUN dotnet restore

# Copy everything else and build
COPY . .
RUN dotnet publish -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Copy published app
COPY --from=build /app/publish .

# Expose port
EXPOSE 5000

# Set environment
ENV ASPNETCORE_URLS=http://+:5000

# Run app
ENTRYPOINT ["dotnet", "ProductApi.dll"]
EOF
```

Créez .dockerignore:

```bash
cat > .dockerignore << 'EOF'
bin/
obj/
*.user
.vs/
.vscode/
EOF
```

==> **Ce qu'on a appris:**
- Multi-stage build = image plus petite
- sdk:8.0 = pour build (avec compilateur)
- aspnet:8.0 = pour runtime (sans compilateur, plus léger)
- dotnet restore = télécharger dépendances
- dotnet publish = compiler et préparer pour production
- COPY --from=build = copier depuis stage précédent
- ASPNETCORE_URLS = définir port d'écoute

-------------------------------------

## 9) Ajouter au docker-compose

Dans cette section, on ajoute l'API au docker-compose.

Modifiez docker-compose.yml:

```bash
cd ~/Projet_02

cat > docker-compose.yml << 'EOF'
version: '3.8'

services:
  api:
    build: ./services/inventory-api
    ports:
      - "3000:3000"
    environment:
      - NODE_ENV=development
      - DB_HOST=postgres
    depends_on:
      - postgres
    networks:
      - app-network

  product-api:
    build: ./services/product-api/ProductApi
    ports:
      - "5000:5000"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
    depends_on:
      - postgres
    networks:
      - app-network

  postgres:
    image: postgres:15-alpine
    environment:
      - POSTGRES_DB=stockdb
      - POSTGRES_USER=admin
      - POSTGRES_PASSWORD=secret123
    ports:
      - "5432:5432"
    volumes:
      - postgres_data:/var/lib/postgresql/data
      - ./database/init.sql:/docker-entrypoint-initdb.d/init.sql
    networks:
      - app-network

  redis:
    image: redis:7-alpine
    ports:
      - "6379:6379"
    networks:
      - app-network

networks:
  app-network:
    driver: bridge

volumes:
  postgres_data:
EOF
```

==> **Ce qu'on a appris:**
- Chaque service a sa propre section
- build = chemin vers Dockerfile
- depends_on = ordre de démarrage
- environment = variables d'environnement
- Tous les services sur le même network peuvent communiquer

-------------------------------------

## 10) Tester l'API

Dans cette section, on lance et teste l'API.

Construisez et lancez:

```bash
cd ~/Projet_02
docker compose up -d --build product-api
```

Attendez 10 secondes puis vérifiez les logs:

```bash
docker compose logs product-api
```

Testez les endpoints:

```bash
# GET tous les produits
curl http://localhost:5000/api/products

# GET avec pagination
curl "http://localhost:5000/api/products?page=1&pageSize=5"

# GET un produit
curl http://localhost:5000/api/products/1

# GET produits en rupture
curl http://localhost:5000/api/products/low-stock

# POST créer un produit
curl -X POST http://localhost:5000/api/products \
  -H "Content-Type: application/json" \
  -d '{
    "name": "New Product",
    "sku": "NEW-001",
    "description": "Test product",
    "quantity": 100,
    "price": 99.99,
    "category": "Test"
  }'

# PUT modifier un produit
curl -X PUT http://localhost:5000/api/products/1 \
  -H "Content-Type: application/json" \
  -d '{
    "id": 1,
    "name": "Updated Product",
    "sku": "LAP-DEL-001",
    "quantity": 75,
    "price": 1199.99,
    "category": "Computers",
    "reorderLevel": 10,
    "isActive": true
  }'

# DELETE supprimer un produit
curl -X DELETE http://localhost:5000/api/products/5
```

Testez avec Swagger:

```bash
# Ouvrez dans le navigateur
echo "http://localhost:5000/swagger"
```

==> **Ce qu'on a appris:**
- `docker compose up -d --build` rebuild et démarre
- `docker compose logs service` voir les logs
- API REST CRUD complet: GET, POST, PUT, DELETE
- `-H "Content-Type: application/json"` = header JSON
- `-d` = body de la requête
- Swagger = documentation interactive auto-générée

-------------------------------------

## 11) Créer des DTOs (Data Transfer Objects)

Dans cette section, on sépare les modèles DB des modèles API.

Créez le dossier DTOs:

```bash
cd ~/Projet_02/services/product-api/ProductApi
mkdir DTOs
```

Créez ProductDto.cs:

```bash
cat > DTOs/ProductDto.cs << 'EOF'
namespace ProductApi.DTOs;

public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? SupplierId { get; set; }
    public string? SupplierName { get; set; }
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public int ReorderLevel { get; set; }
    public string? Category { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateProductDto
{
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? SupplierId { get; set; }
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public int ReorderLevel { get; set; } = 10;
    public string? Category { get; set; }
}

public class UpdateProductDto
{
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? SupplierId { get; set; }
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public int ReorderLevel { get; set; }
    public string? Category { get; set; }
    public bool IsActive { get; set; }
}
EOF
```

==> **Ce qu'on a appris:**
- DTOs = classes pour transfert de données
- Séparent modèles DB des modèles API
- ProductDto = pour réponses (avec ID, dates, etc.)
- CreateProductDto = pour création (sans ID)
- UpdateProductDto = pour modification
- Permet de cacher certains champs (ex: password)
- Plus facile à versionner l'API

-------------------------------------

## 12) Ajouter validation

Dans cette section, on valide les données entrantes.

Installez le package:

```bash
cd ~/Projet_02/services/product-api/ProductApi
dotnet add package System.ComponentModel.Annotations
```

Modifiez CreateProductDto.cs avec validation:

```bash
cat > DTOs/ProductDto.cs << 'EOF'
using System.ComponentModel.DataAnnotations;

namespace ProductApi.DTOs;

public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? SupplierId { get; set; }
    public string? SupplierName { get; set; }
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public int ReorderLevel { get; set; }
    public string? Category { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateProductDto
{
    [Required(ErrorMessage = "Name is required")]
    [StringLength(255, MinimumLength = 3, ErrorMessage = "Name must be between 3 and 255 characters")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "SKU is required")]
    [StringLength(100, ErrorMessage = "SKU cannot exceed 100 characters")]
    public string Sku { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters")]
    public string? Description { get; set; }

    public int? SupplierId { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Quantity must be positive")]
    public int Quantity { get; set; }

    [Range(0.01, double.MaxValue, ErrorMessage = "Price must be greater than 0")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Reorder level must be positive")]
    public int ReorderLevel { get; set; } = 10;

    [StringLength(100, ErrorMessage = "Category cannot exceed 100 characters")]
    public string? Category { get; set; }
}

public class UpdateProductDto
{
    [Required(ErrorMessage = "Name is required")]
    [StringLength(255, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "SKU is required")]
    [StringLength(100)]
    public string Sku { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public int? SupplierId { get; set; }

    [Range(0, int.MaxValue)]
    public int Quantity { get; set; }

    [Range(0.01, double.MaxValue)]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue)]
    public int ReorderLevel { get; set; }

    [StringLength(100)]
    public string? Category { get; set; }

    public bool IsActive { get; set; }
}
EOF
```

==> **Ce qu'on a appris:**
- [Required] = champ obligatoire
- [StringLength] = longueur min/max
- [Range] = valeur min/max
- [ApiController] valide automatiquement
- Retourne 400 Bad Request si validation échoue
- ErrorMessage = message d'erreur personnalisé

-------------------------------------

## 13) Créer un script de test

Dans cette section, on crée un script pour tester l'API facilement.

Créez test-api.sh:

```bash
cd ~/Projet_02
mkdir -p scripts
cat > scripts/test-api.sh << 'EOF'
#!/bin/bash

API_URL="http://localhost:5000/api"

echo "=========================================="
echo "Testing Product API"
echo "=========================================="

echo -e "\n1. GET all products:"
curl -s "$API_URL/products" | jq '.'

echo -e "\n2. GET product by ID (1):"
curl -s "$API_URL/products/1" | jq '.'

echo -e "\n3. GET low stock products:"
curl -s "$API_URL/products/low-stock" | jq '.'

echo -e "\n4. POST create new product:"
curl -s -X POST "$API_URL/products" \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Test Product",
    "sku": "TEST-001",
    "description": "Created by test script",
    "quantity": 50,
    "price": 199.99,
    "category": "Test"
  }' | jq '.'

echo -e "\n5. GET products with pagination:"
curl -s "$API_URL/products?page=1&pageSize=3" | jq '.'

echo -e "\n=========================================="
echo "Tests completed!"
echo "=========================================="
EOF

chmod +x scripts/test-api.sh
```

Vérifiez si jq est installé:

```bash
jq --version
```

Si pas installé, installez jq (pour formater JSON):

```bash
# Sur Ubuntu/Debian
sudo apt-get update && sudo apt-get install -y jq

# Ou via snap (alternative sans apt)
sudo snap install jq

# Sur macOS
brew install jq
```

Testez:

```bash
cd ~/Projet_02
./scripts/test-api.sh
```

==> **Ce qu'on a appris:**
- jq = outil pour parser et formater JSON
- Scripts bash = automatiser les tests
- `-s` dans curl = mode silencieux (pas de barre progression)
- `| jq '.'` = formatter le JSON
- chmod +x = rendre exécutable

-------------------------------------

## Résumé des commandes essentielles

.NET CLI:
```bash
dotnet --version                          # Version du SDK
dotnet new webapi -n MyApi               # Nouveau projet API
dotnet add package PackageName           # Ajouter package
dotnet restore                           # Restaurer dépendances
dotnet build                             # Compiler
dotnet run                               # Lancer
dotnet publish -c Release -o ./publish   # Publier
```

Entity Framework:
```bash
dotnet ef migrations add InitialCreate   # Créer migration
dotnet ef database update                # Appliquer migration
dotnet ef migrations list                # Lister migrations
dotnet ef database drop                  # Supprimer DB
```

Docker:
```bash
docker compose up -d --build product-api  # Build et lancer
docker compose logs -f product-api        # Voir logs
docker compose restart product-api        # Redémarrer
docker compose exec product-api sh        # Shell dans container
```

Test API:
```bash
curl http://localhost:5000/api/products                    # GET
curl -X POST http://localhost:5000/api/products -H "..." -d '{...}'  # POST
curl -X PUT http://localhost:5000/api/products/1 -H "..." -d '{...}' # PUT
curl -X DELETE http://localhost:5000/api/products/1        # DELETE
```

-------------------------------------

## Conclusion

Vous maîtrisez maintenant:
- ✅ Création projet .NET Web API
- ✅ Entity Framework Core avec PostgreSQL
- ✅ Modèles et DbContext
- ✅ Controllers REST avec CRUD complet
- ✅ DTOs et validation
- ✅ Dockerisation d'API .NET
- ✅ Intégration avec docker-compose
- ✅ Tests avec curl et scripts
- ✅ Swagger pour documentation

**Prochaine étape:** TP04 - RabbitMQ & Message Streaming où vous allez ajouter la communication asynchrone

**Votre projet maintenant:**
```
Projet_02/
├── docker-compose.yml
├── .env
├── services/
│   ├── inventory-api/        (Node.js - TP01)
│   └── product-api/
│       └── ProductApi/
│           ├── ProductApi.csproj
│           ├── Program.cs
│           ├── Dockerfile
│           ├── Models/
│           ├── Data/
│           ├── Controllers/
│           └── DTOs/
├── database/
│   └── init.sql
└── scripts/
    ├── backup.sh
    └── test-api.sh
```
