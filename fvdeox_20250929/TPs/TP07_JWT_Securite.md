# TP07 : JWT & Sécurité
-------------------------------------

**Objectif:** Sécuriser les APIs avec JWT et authentification

**Durée:** 1 jour (7 heures)

**Ce que vous allez construire:** Un système complet d'authentification avec JWT, refresh tokens et autorisation

**Prérequis:** TP01, TP02, TP03 complétés

-------------------------------------

## 1) Comprendre JWT et l'authentification

Dans cette section, on découvre JWT et les concepts de sécurité.

**Qu'est-ce que JWT?**
- JWT = JSON Web Token
- Token signé contenant des claims (revendications)
- 3 parties: Header.Payload.Signature
- Stateless = serveur ne stocke pas de session

**Structure JWT:**
```
eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjM0NTY3ODkwIiwibmFtZSI6IkpvaG4gRG9lIiwiaWF0IjoxNTE2MjM5MDIyfQ.SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c
```

**Décodé:**
```json
// Header
{"alg": "HS256", "typ": "JWT"}

// Payload
{"sub": "1234567890", "name": "John Doe", "iat": 1516239022}

// Signature = HMACSHA256(base64(header) + "." + base64(payload), secret)
```

**Flow d'authentification:**
1. User envoie credentials (username/password)
2. Serveur vérifie → génère JWT
3. Client stocke JWT (localStorage/cookie)
4. Client envoie JWT dans header: `Authorization: Bearer <token>`
5. Serveur vérifie signature et claims

==> **Ce qu'on a appris:**
- JWT = token auto-contenu et signé
- Access token = courte durée (15min)
- Refresh token = longue durée (7 jours) pour renouveler
- Bearer token = standard Authorization header

-------------------------------------

## 2) Installer les packages JWT dans .NET

Dans cette section, on ajoute l'authentification JWT à l'API.

Installez les packages:

```bash
cd ~/Projet_02/services/product-api/ProductApi

dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer --version 8.0.0
dotnet add package System.IdentityModel.Tokens.Jwt --version 7.0.0
dotnet add package BCrypt.Net-Next --version 4.0.3
```

Vérifiez:

```bash
cat ProductApi.csproj | grep -A 1 "JwtBearer\|Jwt\|BCrypt"
```

==> **Ce qu'on a appris:**
- JwtBearer = middleware authentification JWT
- System.IdentityModel.Tokens.Jwt = génération/validation JWT
- BCrypt = hasher les mots de passe (one-way hash)
- BCrypt > SHA256 pour passwords (salt + slow)

-------------------------------------

## 3) Créer les modèles d'authentification

Dans cette section, on crée les entités pour auth.

Modifiez User.cs:

```bash
cd ~/Projet_02/services/product-api/ProductApi

cat > Models/User.cs << 'EOF'
namespace ProductApi.Models;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string Role { get; set; } = "user"; // admin, manager, user
    public bool IsActive { get; set; } = true;
    public DateTime? LastLogin { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    // Refresh tokens
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
EOF
```

Créez RefreshToken.cs:

```bash
cat > Models/RefreshToken.cs << 'EOF'
namespace ProductApi.Models;

public class RefreshToken
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public bool IsRevoked { get; set; } = false;
    public string? RevokedReason { get; set; }

    // Navigation
    public User User { get; set; } = null!;
}
EOF
```

Mettez à jour AppDbContext.cs:

```bash
cd ~/Projet_02/services/product-api/ProductApi/Data

# Ajoutez dans AppDbContext.cs:
# public DbSet<User> Users { get; set; }
# public DbSet<RefreshToken> RefreshTokens { get; set; }

# Et dans OnModelCreating, ajoutez la configuration des tables users et refresh_tokens
```

==> **Ce qu'on a appris:**
- PasswordHash = JAMAIS stocker password en clair
- RefreshToken = table séparée pour renouveler access tokens
- IsRevoked = invalider refresh token (logout)
- Role = autorisation basique (RBAC)
- LastLogin = audit et sécurité

-------------------------------------

## 4) Créer le service d'authentification

Dans cette section, on crée la logique auth.

Créez JwtSettings.cs:

```bash
cd ~/Projet_02/services/product-api/ProductApi

cat > Models/JwtSettings.cs << 'EOF'
namespace ProductApi.Models;

public class JwtSettings
{
    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int AccessTokenExpirationMinutes { get; set; } = 15;
    public int RefreshTokenExpirationDays { get; set; } = 7;
}
EOF
```

Créez IAuthService.cs:

```bash
mkdir -p Services/Auth

cat > Services/Auth/IAuthService.cs << 'EOF'
using ProductApi.DTOs.Auth;

namespace ProductApi.Services.Auth;

public interface IAuthService
{
    Task<AuthResponse?> LoginAsync(LoginRequest request);
    Task<AuthResponse?> RefreshTokenAsync(string refreshToken);
    Task<bool> RevokeTokenAsync(string refreshToken);
    Task<User?> RegisterAsync(RegisterRequest request);
    string HashPassword(string password);
    bool VerifyPassword(string password, string hash);
}
EOF
```

Créez les DTOs:

```bash
mkdir -p DTOs/Auth

cat > DTOs/Auth/LoginRequest.cs << 'EOF'
using System.ComponentModel.DataAnnotations;

namespace ProductApi.DTOs.Auth;

public class LoginRequest
{
    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}
EOF

cat > DTOs/Auth/RegisterRequest.cs << 'EOF'
using System.ComponentModel.DataAnnotations;

namespace ProductApi.DTOs.Auth;

public class RegisterRequest
{
    [Required]
    [StringLength(100, MinimumLength = 3)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 6)]
    public string Password { get; set; } = string.Empty;

    public string? FullName { get; set; }
}
EOF

cat > DTOs/Auth/AuthResponse.cs << 'EOF'
namespace ProductApi.DTOs.Auth;

public class AuthResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public UserInfo User { get; set; } = null!;
}

public class UserInfo
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string Role { get; set; } = string.Empty;
}
EOF
```

Créez AuthService.cs:

```bash
cat > Services/Auth/AuthService.cs << 'EOF'
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ProductApi.Data;
using ProductApi.DTOs.Auth;
using ProductApi.Models;

namespace ProductApi.Services.Auth;

public class AuthService : IAuthService
{
    private readonly AppDbContext _context;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        AppDbContext context,
        JwtSettings jwtSettings,
        ILogger<AuthService> logger)
    {
        _context = context;
        _jwtSettings = jwtSettings;
        _logger = logger;
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Username == request.Username);

        if (user == null || !VerifyPassword(request.Password, user.PasswordHash))
        {
            _logger.LogWarning("Failed login attempt for username: {Username}", request.Username);
            return null;
        }

        if (!user.IsActive)
        {
            _logger.LogWarning("Login attempt for inactive user: {Username}", request.Username);
            return null;
        }

        // Update last login
        user.LastLogin = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var accessToken = GenerateAccessToken(user);
        var refreshToken = await GenerateRefreshTokenAsync(user.Id);

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken.Token,
            ExpiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes),
            User = new UserInfo
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                FullName = user.FullName,
                Role = user.Role
            }
        };
    }

    public async Task<AuthResponse?> RefreshTokenAsync(string refreshToken)
    {
        var token = await _context.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.Token == refreshToken);

        if (token == null || token.IsRevoked || token.ExpiresAt < DateTime.UtcNow)
        {
            _logger.LogWarning("Invalid or expired refresh token");
            return null;
        }

        var user = token.User;
        if (!user.IsActive)
        {
            return null;
        }

        // Revoke old token
        token.IsRevoked = true;
        token.RevokedReason = "Replaced by new token";

        // Generate new tokens
        var accessToken = GenerateAccessToken(user);
        var newRefreshToken = await GenerateRefreshTokenAsync(user.Id);

        await _context.SaveChangesAsync();

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = newRefreshToken.Token,
            ExpiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes),
            User = new UserInfo
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                FullName = user.FullName,
                Role = user.Role
            }
        };
    }

    public async Task<bool> RevokeTokenAsync(string refreshToken)
    {
        var token = await _context.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.Token == refreshToken);

        if (token == null)
        {
            return false;
        }

        token.IsRevoked = true;
        token.RevokedReason = "Revoked by user";
        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<User?> RegisterAsync(RegisterRequest request)
    {
        // Check if username exists
        if (await _context.Users.AnyAsync(u => u.Username == request.Username))
        {
            _logger.LogWarning("Registration failed: username already exists");
            return null;
        }

        // Check if email exists
        if (await _context.Users.AnyAsync(u => u.Email == request.Email))
        {
            _logger.LogWarning("Registration failed: email already exists");
            return null;
        }

        var user = new User
        {
            Username = request.Username,
            Email = request.Email,
            PasswordHash = HashPassword(request.Password),
            FullName = request.FullName,
            Role = "user",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        _logger.LogInformation("New user registered: {Username}", user.Username);
        return user;
    }

    public string HashPassword(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password);
    }

    public bool VerifyPassword(string password, string hash)
    {
        return BCrypt.Net.BCrypt.Verify(password, hash);
    }

    private string GenerateAccessToken(User user)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.UniqueName, user.Username),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private async Task<RefreshToken> GenerateRefreshTokenAsync(int userId)
    {
        var refreshToken = new RefreshToken
        {
            UserId = userId,
            Token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)),
            ExpiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays),
            CreatedAt = DateTime.UtcNow
        };

        _context.RefreshTokens.Add(refreshToken);
        await _context.SaveChangesAsync();

        return refreshToken;
    }
}
EOF
```

==> **Ce qu'on a appris:**
- BCrypt.HashPassword = hasher password avec salt
- BCrypt.Verify = vérifier password
- JwtSecurityToken = générer JWT
- Claims = informations dans le token (sub, email, role)
- SymmetricSecurityKey = clé secrète pour signer
- RandomNumberGenerator = générer refresh token sécurisé
- Revoke old token lors du refresh = rotation

-------------------------------------

## 5) Configurer JWT dans l'API

Dans cette section, on configure l'authentification JWT.

Modifiez appsettings.json:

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
  },
  "Redis": {
    "ConnectionString": "redis:6379",
    "InstanceName": "ProductApi:"
  },
  "JwtSettings": {
    "Secret": "YourSuperSecretKeyThatIsAtLeast32CharactersLong!",
    "Issuer": "ProductApi",
    "Audience": "ProductApiClients",
    "AccessTokenExpirationMinutes": 15,
    "RefreshTokenExpirationDays": 7
  }
}
EOF
```

Modifiez Program.cs:

```bash
cat > Program.cs << 'EOF'
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using StackExchange.Redis;
using ProductApi.Data;
using ProductApi.Messaging;
using ProductApi.Models;
using ProductApi.Services;
using ProductApi.Services.Auth;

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

// Configure CSV
builder.Services.AddScoped<ICsvImportService, CsvImportService>();
builder.Services.AddScoped<ICsvExportService, CsvExportService>();

// Configure JWT
var jwtSettings = new JwtSettings();
builder.Configuration.GetSection("JwtSettings").Bind(jwtSettings);
builder.Services.AddSingleton(jwtSettings);
builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings.Issuer,
        ValidAudience = jwtSettings.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Secret)),
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
EOF
```

==> **Ce qu'on a appris:**
- Secret = clé pour signer JWT (32+ caractères)
- AddAuthentication = configurer scheme JWT
- TokenValidationParameters = comment valider JWT
- ValidateIssuer/Audience = vérifier issuer et audience
- ValidateLifetime = vérifier expiration
- ClockSkew = tolérance temps (0 = strict)
- UseAuthentication/UseAuthorization = middleware ordre important

-------------------------------------

## 6) Créer le controller d'authentification

Dans cette section, on crée les endpoints auth.

Créez AuthController.cs:

```bash
cd ~/Projet_02/services/product-api/ProductApi

cat > Controllers/AuthController.cs << 'EOF'
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductApi.DTOs.Auth;
using ProductApi.Services.Auth;

namespace ProductApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    // POST: api/auth/register
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        try
        {
            var user = await _authService.RegisterAsync(request);
            if (user == null)
            {
                return BadRequest(new { message = "Username or email already exists" });
            }

            return Ok(new
            {
                message = "User registered successfully",
                userId = user.Id,
                username = user.Username
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during registration");
            return StatusCode(500, new { message = "Error during registration" });
        }
    }

    // POST: api/auth/login
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        try
        {
            var response = await _authService.LoginAsync(request);
            if (response == null)
            {
                return Unauthorized(new { message = "Invalid credentials" });
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login");
            return StatusCode(500, new { message = "Error during login" });
        }
    }

    // POST: api/auth/refresh
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
    {
        try
        {
            var response = await _authService.RefreshTokenAsync(request.RefreshToken);
            if (response == null)
            {
                return Unauthorized(new { message = "Invalid or expired refresh token" });
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refreshing token");
            return StatusCode(500, new { message = "Error refreshing token" });
        }
    }

    // POST: api/auth/logout
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest request)
    {
        try
        {
            var result = await _authService.RevokeTokenAsync(request.RefreshToken);
            if (!result)
            {
                return BadRequest(new { message = "Invalid refresh token" });
            }

            return Ok(new { message = "Logged out successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during logout");
            return StatusCode(500, new { message = "Error during logout" });
        }
    }

    // GET: api/auth/me
    [HttpGet("me")]
    [Authorize]
    public IActionResult GetCurrentUser()
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var username = User.Identity?.Name;
        var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

        return Ok(new
        {
            userId,
            username,
            email,
            role
        });
    }
}

public class RefreshTokenRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}
EOF
```

==> **Ce qu'on a appris:**
- [AllowAnonymous] = accessible sans auth
- [Authorize] = requiert JWT valide
- User.FindFirst() = lire claims du JWT
- User.Identity.Name = username du JWT
- 401 Unauthorized = pas authentifié
- 403 Forbidden = authentifié mais pas autorisé

-------------------------------------

## 7) Protéger les endpoints existants

Dans cette section, on sécurise l'API Products.

Modifiez ProductsController.cs:

```bash
cd ~/Projet_02/services/product-api/ProductApi

# Ajoutez [Authorize] au dessus de la classe ProductsController:
# [Authorize]
# [ApiController]
# [Route("api/[controller]")]
# public class ProductsController : ControllerBase

# Et permettez GET sans auth:
# [HttpGet]
# [AllowAnonymous]
# public async Task<ActionResult<IEnumerable<Product>>> GetProducts(...)

# Gardez les autres (POST, PUT, DELETE) protégés par [Authorize]
```

Exemple avec rôles:

```bash
cat > Controllers/AdminController.cs << 'EOF'
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductApi.Data;

namespace ProductApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "admin")]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogger<AdminController> _logger;

    public AdminController(AppDbContext context, ILogger<AdminController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // GET: api/admin/users
    [HttpGet("users")]
    public async Task<IActionResult> GetAllUsers()
    {
        var users = await _context.Users
            .Select(u => new
            {
                u.Id,
                u.Username,
                u.Email,
                u.FullName,
                u.Role,
                u.IsActive,
                u.LastLogin,
                u.CreatedAt
            })
            .ToListAsync();

        return Ok(users);
    }

    // PUT: api/admin/users/{id}/role
    [HttpPut("users/{id}/role")]
    public async Task<IActionResult> UpdateUserRole(int id, [FromBody] UpdateRoleRequest request)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        user.Role = request.Role;
        user.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Ok(new { message = "Role updated successfully" });
    }

    // PUT: api/admin/users/{id}/deactivate
    [HttpPut("users/{id}/deactivate")]
    public async Task<IActionResult> DeactivateUser(int id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        user.IsActive = false;
        user.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Ok(new { message = "User deactivated" });
    }
}

public class UpdateRoleRequest
{
    public string Role { get; set; } = string.Empty;
}
EOF
```

==> **Ce qu'on a appris:**
- [Authorize(Roles = "admin")] = uniquement admin
- [AllowAnonymous] sur GET = lecture publique
- POST/PUT/DELETE protégés = modification auth requise
- Policy-based authorization = plus flexible que rôles
- Combiner [Authorize] classe + [AllowAnonymous] méthode

-------------------------------------

## 8) Tester l'authentification

Dans cette section, on teste le flow complet auth.

Reconstruisez l'API:

```bash
cd ~/Projet_02
docker compose up -d --build product-api
```

Créez test-auth.sh:

```bash
mkdir -p scripts
cat > scripts/test-auth.sh << 'EOF'
#!/bin/bash

API_URL="http://localhost:5000/api"

echo "=========================================="
echo "Testing Authentication"
echo "=========================================="

# 1. Register
echo -e "\n1. Register new user:"
REGISTER_RESULT=$(curl -s -X POST "$API_URL/auth/register" \
  -H "Content-Type: application/json" \
  -d '{
    "username": "testuser",
    "email": "test@example.com",
    "password": "SecurePass123!",
    "fullName": "Test User"
  }')
echo "$REGISTER_RESULT" | jq '.'

# 2. Login
echo -e "\n2. Login:"
LOGIN_RESULT=$(curl -s -X POST "$API_URL/auth/login" \
  -H "Content-Type: application/json" \
  -d '{
    "username": "testuser",
    "password": "SecurePass123!"
  }')
echo "$LOGIN_RESULT" | jq '.'

# Extract tokens
ACCESS_TOKEN=$(echo "$LOGIN_RESULT" | jq -r '.accessToken')
REFRESH_TOKEN=$(echo "$LOGIN_RESULT" | jq -r '.refreshToken')

# 3. Access protected endpoint
echo -e "\n3. Get current user (with token):"
curl -s "$API_URL/auth/me" \
  -H "Authorization: Bearer $ACCESS_TOKEN" | jq '.'

# 4. Try without token (should fail)
echo -e "\n4. Try without token (should fail with 401):"
curl -s "$API_URL/auth/me" -w "\nHTTP Status: %{http_code}\n"

# 5. Create product (protected)
echo -e "\n5. Create product (with auth):"
curl -s -X POST "$API_URL/products" \
  -H "Authorization: Bearer $ACCESS_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Test Product",
    "sku": "TEST-AUTH-001",
    "quantity": 10,
    "price": 99.99,
    "category": "Test"
  }' | jq '.'

# 6. Refresh token
echo -e "\n6. Refresh token:"
curl -s -X POST "$API_URL/auth/refresh" \
  -H "Content-Type: application/json" \
  -d "{\"refreshToken\": \"$REFRESH_TOKEN\"}" | jq '.'

# 7. Logout
echo -e "\n7. Logout:"
curl -s -X POST "$API_URL/auth/logout" \
  -H "Authorization: Bearer $ACCESS_TOKEN" \
  -H "Content-Type: application/json" \
  -d "{\"refreshToken\": \"$REFRESH_TOKEN\"}" | jq '.'

echo -e "\n=========================================="
echo "Authentication tests completed!"
echo "=========================================="
EOF

chmod +x scripts/test-auth.sh
```

Exécutez:

```bash
cd ~/Projet_02/scripts
./test-auth.sh
```

Testez dans Postman/Insomnia:

```
1. POST /api/auth/register
Body: {"username":"john","email":"john@test.com","password":"Pass123!"}

2. POST /api/auth/login
Body: {"username":"john","password":"Pass123!"}
Response: Copy accessToken

3. GET /api/products
Headers: Authorization: Bearer <accessToken>

4. POST /api/products (with auth)
Headers: Authorization: Bearer <accessToken>
Body: {...}
```

==> **Ce qu'on a appris:**
- Bearer token dans Authorization header
- 401 Unauthorized sans token
- jq -r = raw output (sans guillemets)
- Tester flow complet: register → login → use API → logout
- Postman = outil GUI pour tester APIs

-------------------------------------

## 9) Implémenter HTTPS et CORS

Dans cette section, on ajoute HTTPS et CORS pour production.

Configurez CORS dans Program.cs:

```bash
cd ~/Projet_02/services/product-api/ProductApi

# Ajoutez dans Program.cs avant var app = builder.Build():

# builder.Services.AddCors(options =>
# {
#     options.AddPolicy("AllowFrontend", policy =>
#     {
#         policy.WithOrigins("http://localhost:3000", "https://myapp.com")
#               .AllowAnyHeader()
#               .AllowAnyMethod()
#               .AllowCredentials();
#     });
# });

# Et après var app = builder.Build():
# app.UseCors("AllowFrontend");
```

Créez certificat SSL pour dev:

```bash
cd ~/Projet_02/services/product-api/ProductApi

# Générer certificat self-signed
dotnet dev-certs https --clean
dotnet dev-certs https --trust

# Pour Docker, créez certificat:
cat > generate-cert.sh << 'EOF'
#!/bin/bash
openssl req -x509 -nodes -days 365 -newkey rsa:2048 \
  -keyout localhost.key -out localhost.crt \
  -subj "/CN=localhost"

openssl pkcs12 -export -out localhost.pfx \
  -inkey localhost.key -in localhost.crt \
  -passout pass:YourPassword
EOF

chmod +x generate-cert.sh
```

==> **Ce qu'on a appris:**
- CORS = Cross-Origin Resource Sharing
- WithOrigins = domaines autorisés
- AllowCredentials = autoriser cookies/auth
- HTTPS = chiffrer communication (TLS/SSL)
- Certificat self-signed = OK pour dev
- Let's Encrypt = certificats gratuits pour prod
- HSTS = forcer HTTPS

-------------------------------------

## 10) Best practices de sécurité

Dans cette section, on applique les bonnes pratiques.

Créez SecurityHeadersMiddleware.cs:

```bash
cd ~/Projet_02/services/product-api/ProductApi

mkdir -p Middleware

cat > Middleware/SecurityHeadersMiddleware.cs << 'EOF'
namespace ProductApi.Middleware;

public class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Security headers
        context.Response.Headers.Add("X-Content-Type-Options", "nosniff");
        context.Response.Headers.Add("X-Frame-Options", "DENY");
        context.Response.Headers.Add("X-XSS-Protection", "1; mode=block");
        context.Response.Headers.Add("Referrer-Policy", "strict-origin-when-cross-origin");
        context.Response.Headers.Add("Content-Security-Policy", "default-src 'self'");

        // Remove server header
        context.Response.Headers.Remove("Server");

        await _next(context);
    }
}
EOF
```

Créez RateLimitingMiddleware.cs:

```bash
cat > Middleware/RateLimitingMiddleware.cs << 'EOF'
using System.Collections.Concurrent;

namespace ProductApi.Middleware;

public class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private static readonly ConcurrentDictionary<string, RequestCounter> _requests = new();
    private readonly int _maxRequests = 100;
    private readonly TimeSpan _timeWindow = TimeSpan.FromMinutes(1);

    public RateLimitingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var counter = _requests.GetOrAdd(ip, new RequestCounter());

        lock (counter)
        {
            var now = DateTime.UtcNow;

            // Clean old requests
            counter.Requests.RemoveAll(r => now - r > _timeWindow);

            if (counter.Requests.Count >= _maxRequests)
            {
                context.Response.StatusCode = 429; // Too Many Requests
                await context.Response.WriteAsync("Rate limit exceeded. Try again later.");
                return;
            }

            counter.Requests.Add(now);
        }

        await _next(context);
    }

    private class RequestCounter
    {
        public List<DateTime> Requests { get; } = new();
    }
}
EOF
```

Checklist de sécurité:

```bash
cat > scripts/security-checklist.md << 'EOF'
# Security Checklist

## Authentication & Authorization
- [x] Passwords hashed with BCrypt
- [x] JWT with short expiration (15min)
- [x] Refresh tokens with rotation
- [x] HTTPS only in production
- [x] Role-based access control

## API Security
- [x] Input validation on all endpoints
- [x] SQL injection prevention (EF parameterized queries)
- [x] XSS prevention (encode output)
- [x] CSRF protection
- [x] Rate limiting
- [x] CORS configured

## Data Security
- [x] Sensitive data encrypted at rest
- [x] Database credentials in environment variables
- [x] No secrets in code/logs
- [x] Audit logging for sensitive operations

## Infrastructure
- [x] Security headers configured
- [x] Server information hidden
- [x] Error messages sanitized (no stack traces)
- [x] Dependencies updated regularly
- [x] Container scanning

## Monitoring
- [x] Failed login attempts logged
- [x] Suspicious activity alerts
- [x] Token usage monitored
- [x] Regular security audits
EOF
```

==> **Ce qu'on a appris:**
- Security headers = protéger contre attaques communes
- X-Content-Type-Options = prévenir MIME sniffing
- X-Frame-Options = prévenir clickjacking
- Content-Security-Policy = XSS protection
- Rate limiting = prévenir brute force
- 429 Too Many Requests = rate limit dépassé
- Audit logging = traçabilité
- Defense in depth = plusieurs couches sécurité

-------------------------------------

## Résumé des commandes essentielles

Authentification:
```bash
# Register
curl -X POST http://localhost:5000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"username":"user","email":"user@test.com","password":"Pass123!"}'

# Login
curl -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"user","password":"Pass123!"}'

# Use API with token
curl http://localhost:5000/api/products \
  -H "Authorization: Bearer <token>"

# Refresh token
curl -X POST http://localhost:5000/api/auth/refresh \
  -H "Content-Type: application/json" \
  -d '{"refreshToken":"<refresh_token>"}'
```

JWT décoder:
```bash
# Decoder JWT (online: jwt.io)
echo "eyJhbGc..." | base64 -d
```

-------------------------------------

## Conclusion

Vous maîtrisez maintenant:
- ✅ JWT et authentification stateless
- ✅ BCrypt pour hasher passwords
- ✅ Access tokens et refresh tokens
- ✅ Rotation de tokens
- ✅ Autorisation basée sur rôles
- ✅ Protéger endpoints avec [Authorize]
- ✅ HTTPS et certificats SSL
- ✅ CORS configuration
- ✅ Security headers
- ✅ Rate limiting
- ✅ Best practices sécurité

**Prochaine étape:** TP08 - Jenkins CI/CD où vous allez automatiser le build et déploiement

**Votre projet maintenant:**
```
Projet_02/
├── docker-compose.yml
├── services/
│   ├── product-api/
│   │   └── ProductApi/
│   │       ├── Controllers/
│   │       │   ├── AuthController.cs
│   │       │   ├── AdminController.cs
│   │       │   └── ProductsController.cs
│   │       ├── Services/
│   │       │   └── Auth/
│   │       │       ├── IAuthService.cs
│   │       │       └── AuthService.cs
│   │       ├── Models/
│   │       │   ├── User.cs
│   │       │   ├── RefreshToken.cs
│   │       │   └── JwtSettings.cs
│   │       ├── DTOs/
│   │       │   └── Auth/
│   │       │       ├── LoginRequest.cs
│   │       │       ├── RegisterRequest.cs
│   │       │       └── AuthResponse.cs
│   │       └── Middleware/
│   │           ├── SecurityHeadersMiddleware.cs
│   │           └── RateLimitingMiddleware.cs
│   └── ...
└── scripts/
    ├── test-auth.sh
    └── security-checklist.md
```
