# .NET Platform Guide — ASP.NET Core, EF Core & The Ecosystem

> The C# language guide covers the language. This guide covers the **platform** — the frameworks, patterns, and tools that make .NET apps work.

---

## Table of Contents

1. [What is .NET?](#1-what-is-net)
2. [Project Anatomy](#2-project-anatomy)
3. [Program.cs — The Two Phases](#3-programcs--the-two-phases)
4. [Dependency Injection (DI)](#4-dependency-injection-di)
5. [Controllers and Routing](#5-controllers-and-routing)
6. [Model Binding — FromBody, FromRoute, FromQuery](#6-model-binding--frombody-fromroute-fromquery)
7. [Model Validation](#7-model-validation)
8. [The Middleware Pipeline](#8-the-middleware-pipeline)
9. [Entity Framework Core (The ORM)](#9-entity-framework-core-the-orm)
10. [Migrations](#10-migrations)
11. [The Repository Pattern](#11-the-repository-pattern)
12. [DTOs and Mappers](#12-dtos-and-mappers)
13. [ASP.NET Identity](#13-aspnet-identity)
14. [JWT Authentication](#14-jwt-authentication)
15. [Configuration (appsettings.json)](#15-configuration-appsettingsjson)
16. [HttpClient — Calling External APIs](#16-httpclient--calling-external-apis)
17. [Swagger / OpenAPI](#17-swagger--openapi)
18. [Error Handling](#18-error-handling)
19. [NuGet — Package Management](#19-nuget--package-management)
20. [CLI Commands Cheat Sheet](#20-cli-commands-cheat-sheet)
21. [Architecture Diagram](#21-architecture-diagram)

---

## 1. What is .NET?

| Concept | What it is |
|---|---|
| **.NET** | The runtime + standard library (like Node.js is runtime + std lib for JS) |
| **ASP.NET Core** | Web framework built on .NET (like Express.js for Node) |
| **Entity Framework Core** | ORM for databases (like Sequelize/Prisma for Node) |
| **NuGet** | Package manager (like npm) |
| **C#** | The language (like JavaScript/TypeScript) |

```
Node.js ecosystem:     JavaScript → Node.js → Express → Sequelize → npm
.NET ecosystem:        C#         → .NET    → ASP.NET → EF Core   → NuGet
```

### Key difference from Node

Node is **single-threaded** with an event loop. .NET is **multi-threaded** — each request gets its own thread from a thread pool. Both use `async/await` to avoid blocking, but .NET can truly run code in parallel.

---

## 2. Project Anatomy

### The .csproj file (= package.json)

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>      <!-- Node version equivalent -->
  </PropertyGroup>
  <ItemGroup>
    <!-- Dependencies (like "dependencies" in package.json) -->
    <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="8.0.0" />
    <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
  </ItemGroup>
</Project>
```

| package.json | .csproj |
|---|---|
| `"name"` | Project folder name |
| `"dependencies"` | `<PackageReference>` items |
| `"scripts"` | `dotnet run`, `dotnet build`, etc. |
| `"engines": { "node": "18" }` | `<TargetFramework>net8.0</TargetFramework>` |

### File/folder conventions

```
api/
├── Program.cs              ← Entry point (app.js)
├── api.csproj              ← Dependencies (package.json)
├── appsettings.json        ← Config (.env)
├── Controllers/            ← Route handlers (routes/)
├── Models/                 ← Database entities (models/)
├── Dtos/                   ← Request/response shapes (no Node equivalent — you'd use raw objects)
├── Interfaces/             ← Contracts for DI (TypeScript interfaces, but enforced)
├── Repository/             ← Data access layer (services/ or dao/)
├── Service/                ← Business logic
├── Mappers/                ← Model ↔ DTO conversion
├── Data/                   ← DbContext (database connection config)
├── Migrations/             ← Schema version history
└── bin/ & obj/             ← Build output (node_modules + dist combined)
```

---

## 3. Program.cs — The Two Phases

In Node/Express, `app.js` mixes setup and middleware. .NET separates them into two clear phases:

### Phase 1: Service Registration (before `builder.Build()`)

Register everything the app needs into the **DI container**:

```csharp
var builder = WebApplication.CreateBuilder(args);

// Register services (order doesn't matter here)
builder.Services.AddControllers();                          // Enable controllers
builder.Services.AddDbContext<ApplicationDBContext>(...);    // Register DB
builder.Services.AddIdentity<AppUser, IdentityRole>(...);   // Register auth
builder.Services.AddScoped<IStockRepository, StockRepository>(); // Register DI

var app = builder.Build();   // ← Container is sealed here. No more registrations.
```

### Phase 2: Middleware Pipeline (after `builder.Build()`)

Configure how HTTP requests flow through the app. **ORDER MATTERS** — just like Express `app.use()`:

```csharp
// Each request flows top-to-bottom through these:
app.UseHttpsRedirection();     // 1. Redirect HTTP → HTTPS
app.UseCors(...);              // 2. Handle CORS headers
app.UseAuthentication();       // 3. Read JWT from header, set User
app.UseAuthorization();        // 4. Check [Authorize] attributes
app.MapControllers();          // 5. Route to controller methods

app.Run();                     // Start listening (like app.listen())
```

**Critical ordering rule:** `UseAuthentication()` MUST come before `UseAuthorization()`. Authentication reads the token; authorization checks permissions. Swap them and auth breaks silently.

---

## 4. Dependency Injection (DI)

This is the #1 concept that Node devs struggle with because **Node doesn't have it**.

### The problem DI solves

In Node, you do this:

```javascript
const stockRepo = require('./repository/stockRepo');  // direct import
class StockController {
    getAll() { return stockRepo.findAll(); }
}
```

The controller is **tightly coupled** to `stockRepo`. To test with fake data, you'd need to mock the `require()`.

### How DI works

In .NET, you declare WHAT you need, and the framework GIVES it to you:

```csharp
// 1. DEFINE the contract (interface)
public interface IStockRepository
{
    Task<List<Stock>> GetAllAsync();
}

// 2. IMPLEMENT the contract
public class StockRepository : IStockRepository
{
    public async Task<List<Stock>> GetAllAsync()
    {
        return await _context.Stocks.ToListAsync();
    }
}

// 3. REGISTER in Program.cs (wire interface → implementation)
builder.Services.AddScoped<IStockRepository, StockRepository>();

// 4. INJECT via constructor (framework provides the instance)
public class StockController
{
    private readonly IStockRepository _stockRepo;

    public StockController(IStockRepository stockRepo)  // .NET gives you this
    {
        _stockRepo = stockRepo;
    }
}
```

### Service lifetimes

| Lifetime | Meaning | When to use |
|---|---|---|
| `AddScoped` | One instance per HTTP request | **Most common** — repos, services, DbContext |
| `AddSingleton` | One instance for the entire app | Caches, configuration, stateless helpers |
| `AddTransient` | New instance every time it's injected | Lightweight, stateless utilities |

**Why Scoped for repositories?** Because each HTTP request should get its own DbContext (database connection). If you used Singleton, all requests would share the same connection — race conditions and stale data.

### What can be injected

Anything registered in `Program.cs`, plus built-in services:

```csharp
// Built-in — available without registration:
IConfiguration config              // reads appsettings.json
ILogger<T> logger                  // structured logging
UserManager<AppUser> userManager   // from AddIdentity()
SignInManager<AppUser> signIn      // from AddIdentity()

// Custom — you register these:
IStockRepository stockRepo         // from AddScoped<IStockRepository, StockRepository>()
ITokenService tokenService         // from AddScoped<ITokenService, TokenService>()
```

---

## 5. Controllers and Routing

Controllers are the equivalent of Express route handler files.

### The anatomy

```csharp
[Route("api/stock")]       // Base path — all methods start with /api/stock
[ApiController]             // Enables auto-validation, auto-binding, auto-400
public class StockController : ControllerBase
{
    // ControllerBase provides: Ok(), NotFound(), BadRequest(), CreatedAtAction(), etc.
}
```

### Routing

```csharp
// Class-level route + method-level route combine:
[Route("api/stock")]
public class StockController
{
    [HttpGet]                    // GET /api/stock
    [HttpGet("{id:int}")]        // GET /api/stock/5
    [HttpPost]                   // POST /api/stock
    [HttpPut("{id:int}")]        // PUT /api/stock/5
    [HttpDelete("{id:int}")]     // DELETE /api/stock/5
}

// Route constraints:
// {id:int}     → only matches integers
// {symbol:alpha} → only matches alphabetic strings
// {name:minlength(3)} → minimum 3 characters
```

### Express ↔ ASP.NET routing comparison

```javascript
// Express:
router.get('/', authMiddleware, async (req, res) => {
    const stocks = await stockRepo.findAll();
    res.status(200).json(stocks);
});

router.get('/:id', async (req, res) => {
    const stock = await stockRepo.findById(req.params.id);
    if (!stock) return res.status(404).send();
    res.json(stock);
});
```

```csharp
// ASP.NET Core:
[HttpGet]
[Authorize]
public async Task<IActionResult> GetAll()
{
    var stocks = await _stockRepo.GetAllAsync();
    return Ok(stocks);
}

[HttpGet("{id:int}")]
public async Task<IActionResult> GetById([FromRoute] int id)
{
    var stock = await _stockRepo.GetByIdAsync(id);
    if (stock == null) return NotFound();
    return Ok(stock);
}
```

### Return types — IActionResult

| Method | HTTP Status | Express Equivalent |
|---|---|---|
| `Ok(data)` | 200 | `res.status(200).json(data)` |
| `NotFound()` | 404 | `res.status(404).send()` |
| `BadRequest(errors)` | 400 | `res.status(400).json(errors)` |
| `CreatedAtAction(...)` | 201 + Location header | `res.status(201).json(data)` |
| `NoContent()` | 204 | `res.status(204).send()` |
| `Unauthorized(msg)` | 401 | `res.status(401).json(msg)` |
| `StatusCode(500, err)` | 500 | `res.status(500).json(err)` |

---

## 6. Model Binding — FromBody, FromRoute, FromQuery

ASP.NET automatically maps HTTP request data to method parameters.

```csharp
// [FromRoute] — URL path segments (req.params)
// GET /api/stock/5
[HttpGet("{id:int}")]
public IActionResult GetById([FromRoute] int id) { }

// [FromQuery] — query string parameters (req.query)
// GET /api/stock?Symbol=AAPL&PageSize=10
[HttpGet]
public IActionResult GetAll([FromQuery] QueryObject query) { }

// [FromBody] — request body JSON (req.body)
// POST /api/stock  { "symbol": "AAPL", "price": 150 }
[HttpPost]
public IActionResult Create([FromBody] CreateStockRequestDto dto) { }
```

With `[ApiController]`, `[FromBody]` is inferred for complex types — you don't even need to write it explicitly.

---

## 7. Model Validation

Validation is declarative via attributes on DTO properties. No separate validation library needed.

```csharp
public class CreateStockRequestDto
{
    [Required]
    [MaxLength(10, ErrorMessage = "Symbol cannot be over 10 characters")]
    public string Symbol { get; set; }

    [Required]
    [Range(1, 1000000000)]
    public decimal Purchase { get; set; }
}
```

**`[ApiController]` makes this automatic:** if validation fails, ASP.NET returns a 400 Bad Request with error details — your controller code never even runs.

| Attribute | What it checks |
|---|---|
| `[Required]` | Not null/empty |
| `[MaxLength(n)]` | String max length |
| `[MinLength(n)]` | String min length |
| `[Range(min, max)]` | Numeric range |
| `[EmailAddress]` | Valid email format |
| `[RegularExpression]` | Regex match |
| `[Compare("Other")]` | Two properties match (e.g., password confirm) |

### Express equivalent

```javascript
// Express + Joi:
const schema = Joi.object({
    symbol: Joi.string().required().max(10),
    purchase: Joi.number().required().min(1).max(1000000000),
});
app.post('/api/stock', validate(schema), handler);

// ASP.NET: validation is built into the DTO class — no middleware needed.
```

---

## 8. The Middleware Pipeline

Middleware in ASP.NET works exactly like Express middleware — functions that process requests in order.

```
Request → HTTPS Redirect → CORS → Authentication → Authorization → Controller
                                                                        ↓
Response ← HTTPS Redirect ← CORS ← Authentication ← Authorization ← Controller
```

### Built-in middleware used in this project

| Middleware | Purpose | Express Equivalent |
|---|---|---|
| `UseHttpsRedirection()` | Redirect HTTP → HTTPS | `express-sslify` |
| `UseCors(...)` | Allow cross-origin requests | `cors()` |
| `UseAuthentication()` | Parse JWT from header | `passport.initialize()` |
| `UseAuthorization()` | Check `[Authorize]` attributes | Custom auth middleware |
| `MapControllers()` | Route to controller methods | `app.use('/api', router)` |
| `UseSwagger()` | Serve Swagger JSON | `swagger-jsdoc` |
| `UseSwaggerUI()` | Serve Swagger UI | `swagger-ui-express` |

### Custom middleware (for reference)

```csharp
// You CAN write custom middleware, but this project doesn't need it:
app.Use(async (context, next) =>
{
    Console.WriteLine($"Request: {context.Request.Path}");
    await next();   // Call next middleware
    Console.WriteLine($"Response: {context.Response.StatusCode}");
});
```

---

## 9. Entity Framework Core (The ORM)

EF Core maps C# classes to database tables — like Sequelize or Prisma for Node.

### DbContext — The database connection

```csharp
public class ApplicationDBContext : IdentityDbContext<AppUser>
{
    // Each DbSet = one database table you can query
    public DbSet<Stock> Stocks { get; set; }
    public DbSet<Comment> Comments { get; set; }
    public DbSet<Portfolio> Portfolios { get; set; }
}
```

`DbSet<Stock>` is like `mongoose.model('Stock')` — it gives you a queryable collection.

### Querying (LINQ → SQL translation)

```csharp
// Find by ID
await _context.Stocks.FirstOrDefaultAsync(s => s.Id == 5);
// SQL: SELECT TOP 1 * FROM Stocks WHERE Id = 5

// Filter + sort + paginate
await _context.Stocks
    .Where(s => s.Industry == "Tech")
    .OrderBy(s => s.Symbol)
    .Skip(20).Take(10)
    .ToListAsync();
// SQL: SELECT * FROM Stocks WHERE Industry = 'Tech'
//      ORDER BY Symbol OFFSET 20 ROWS FETCH NEXT 10 ROWS ONLY

// Include related data (Mongoose .populate())
await _context.Stocks
    .Include(s => s.Comments)           // JOIN Comments
    .ThenInclude(c => c.AppUser)        // nested JOIN Users
    .FirstOrDefaultAsync(s => s.Id == 5);
```

### CRUD operations

```csharp
// CREATE — stage an insert
await _context.Stocks.AddAsync(stock);
await _context.SaveChangesAsync();      // execute INSERT

// UPDATE — modify a tracked entity
var stock = await _context.Stocks.FindAsync(id);
stock.Symbol = "NEW";
await _context.SaveChangesAsync();      // EF detects changes, generates UPDATE

// DELETE — stage a remove
_context.Stocks.Remove(stock);
await _context.SaveChangesAsync();      // execute DELETE
```

### Change Tracking — EF Core's magic

When you load an entity from the database, EF Core **tracks** it. If you change any property and call `SaveChangesAsync()`, it automatically generates the correct `UPDATE` SQL — only for the columns you changed.

```csharp
var stock = await _context.Stocks.FindAsync(1);  // EF is now tracking this object
stock.Price = 200;                                 // EF notices this change
await _context.SaveChangesAsync();                // Generates: UPDATE Stocks SET Price=200 WHERE Id=1
// You didn't write any SQL — EF figured it out.
```

### Fluent API — Configuring relationships

```csharp
protected override void OnModelCreating(ModelBuilder builder)
{
    // Composite primary key
    builder.Entity<Portfolio>(x => x.HasKey(p => new { p.AppUserId, p.StockId }));

    // One-to-many relationship
    builder.Entity<Portfolio>()
        .HasOne(u => u.AppUser)        // one user
        .WithMany(u => u.Portfolios)   // has many portfolios
        .HasForeignKey(p => p.AppUserId);
}
```

Sequelize equivalent:
```javascript
Portfolio.belongsTo(User, { foreignKey: 'appUserId' });
User.hasMany(Portfolio);
```

---

## 10. Migrations

Database migrations = version control for your schema.

### The workflow

```bash
# 1. Change a model (e.g., add a property to Stock.cs)
# 2. Generate a migration (creates a C# file describing the change)
dotnet ef migrations add AddCountryToStock

# 3. Apply to the database (runs the SQL)
dotnet ef database update

# Rollback to a previous migration:
dotnet ef database update PreviousMigrationName

# Remove the last unapplied migration:
dotnet ef migrations remove
```

### What a migration file looks like

```csharp
public partial class AddCountryToStock : Migration
{
    // Apply the change
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Country",
            table: "Stocks",
            nullable: true);
    }

    // Rollback the change
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "Country", table: "Stocks");
    }
}
```

### Migrations in this project

| Migration | What it did |
|---|---|
| `init` | Created Stocks + Comments tables |
| `Identity` | Added ASP.NET Identity tables (Users, Roles, Claims, etc.) |
| `SeedRole` | Inserted "Admin" and "User" roles |

---

## 11. The Repository Pattern

An abstraction layer between controllers and the database.

```
Controller → Interface → Repository → DbContext → Database
   ↑                         ↑
 "I need data"         "Here's how I get it"
```

### Why not query the DB directly in controllers?

1. **Testability:** mock the repository interface for unit tests
2. **Single Responsibility:** controller handles HTTP, repository handles data
3. **Reusability:** multiple controllers can use the same repository
4. **Swappability:** change from SQL Server to MongoDB by swapping the repository implementation

### The pattern in practice

```csharp
// Interface (contract):
public interface IStockRepository
{
    Task<List<Stock>> GetAllAsync(QueryObject query);
    Task<Stock?> GetByIdAsync(int id);
}

// Repository (implementation):
public class StockRepository : IStockRepository
{
    private readonly ApplicationDBContext _context;

    public async Task<List<Stock>> GetAllAsync(QueryObject query)
    {
        var stocks = _context.Stocks.AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Symbol))
            stocks = stocks.Where(s => s.Symbol.Contains(query.Symbol));
        return await stocks.ToListAsync();
    }
}

// Controller (consumer):
public class StockController : ControllerBase
{
    private readonly IStockRepository _stockRepo;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] QueryObject query)
    {
        var stocks = await _stockRepo.GetAllAsync(query);
        return Ok(stocks.Select(s => s.ToStockDto()));
    }
}
```

---

## 12. DTOs and Mappers

### Why DTOs?

Models represent your **database structure**. DTOs represent your **API contract**. They're often different:

- **Security:** don't expose `PasswordHash` to the client
- **Shape:** API might flatten nested objects or combine fields
- **Validation:** DTOs have `[Required]`, `[MaxLength]` — models have `[Table]`, `[Column]`
- **Stability:** database can change without breaking the API contract

```
Client ↔ DTO ↔ Mapper ↔ Model ↔ Database
```

### Example

```csharp
// Model (database shape):
public class Stock
{
    public int Id { get; set; }
    public string Symbol { get; set; }
    public List<Comment> Comments { get; set; }     // navigation property
    public List<Portfolio> Portfolios { get; set; }  // navigation property
}

// Response DTO (API shape — no navigation properties):
public class StockDto
{
    public int Id { get; set; }
    public string Symbol { get; set; }
    public List<CommentDto> Comments { get; set; }  // nested DTOs, not models
}

// Request DTO (what the client sends — no Id, with validation):
public class CreateStockRequestDto
{
    [Required]
    [MaxLength(10)]
    public string Symbol { get; set; }
}
```

### Mappers (extension methods for conversion)

```csharp
public static class StockMappers
{
    public static StockDto ToStockDto(this Stock model)
    {
        return new StockDto
        {
            Id = model.Id,
            Symbol = model.Symbol,
            Comments = model.Comments.Select(c => c.ToCommentDto()).ToList()
        };
    }

    public static Stock ToStockFromCreateDTO(this CreateStockRequestDto dto)
    {
        return new Stock { Symbol = dto.Symbol };
    }
}

// Usage in controller:
var stockDto = stock.ToStockDto();      // Model → DTO (for response)
var stock = dto.ToStockFromCreateDTO(); // DTO → Model (for DB insert)
```

### Node equivalent

In Node, you'd typically do this inline:
```javascript
res.json({ id: stock.id, symbol: stock.symbol });  // manual mapping
// or use a library like class-transformer
```

---

## 13. ASP.NET Identity

Built-in user management system. Replaces Passport.js + bcrypt + custom user model.

### What it provides

| Feature | What it does | Node equivalent |
|---|---|---|
| `UserManager<AppUser>` | Create, find, delete users | User model + bcrypt |
| `SignInManager<AppUser>` | Validate passwords | `bcrypt.compare()` |
| `RoleManager` | Manage roles (Admin, User) | Custom role logic |
| Password hashing | Automatic (PBKDF2) | `bcrypt.hash()` |
| Identity tables | Users, Roles, UserRoles, Claims, Tokens | Manual schema |

### Setup in Program.cs

```csharp
builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 12;
    // ... more rules
})
.AddEntityFrameworkStores<ApplicationDBContext>();  // store in SQL Server
```

### Usage in controllers

```csharp
// Register a user:
var user = new AppUser { UserName = "pranjal", Email = "p@test.com" };
var result = await _userManager.CreateAsync(user, "Password123!");
// CreateAsync hashes the password automatically.

// Validate login:
var result = await _signinManager.CheckPasswordSignInAsync(user, password, false);
if (result.Succeeded) { /* valid */ }

// Add to role:
await _userManager.AddToRoleAsync(user, "User");
```

---

## 14. JWT Authentication

### The complete flow

```
1. Client sends POST /api/account/login { username, password }
2. AccountController validates via SignInManager
3. TokenService creates a signed JWT with claims
4. JWT returned in response body
5. Client stores JWT (localStorage in this project)
6. Client sends JWT in header: Authorization: Bearer <token>
7. ASP.NET middleware validates the token automatically
8. [Authorize] attribute allows/denies access
9. Controller reads user info from token claims
```

### Token creation (TokenService.cs)

```csharp
public string CreateToken(AppUser user)
{
    // Claims = data embedded in the JWT payload
    var claims = new List<Claim>
    {
        new Claim(JwtRegisteredClaimNames.Email, user.Email),
        new Claim(JwtRegisteredClaimNames.GivenName, user.UserName)
    };

    var creds = new SigningCredentials(_key, SecurityAlgorithms.HmacSha512Signature);

    var tokenDescriptor = new SecurityTokenDescriptor
    {
        Subject = new ClaimsIdentity(claims),
        Expires = DateTime.Now.AddDays(7),
        SigningCredentials = creds,
        Issuer = _config["JWT:Issuer"],
        Audience = _config["JWT:Audience"]
    };

    var tokenHandler = new JwtSecurityTokenHandler();
    var token = tokenHandler.CreateToken(tokenDescriptor);
    return tokenHandler.WriteToken(token);  // → "eyJhbG..."
}
```

### Token validation (Program.cs)

```csharp
builder.Services.AddAuthentication(...).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["JWT:Issuer"],
        ValidateAudience = true,
        ValidAudience = builder.Configuration["JWT:Audience"],
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(...)
    };
});
```

### Reading the current user from JWT

```csharp
// In any controller with [Authorize]:
var username = User.GetUsername();  // extension method on ClaimsPrincipal
// Extracts the GivenName claim that was set in CreateToken()
```

---

## 15. Configuration (appsettings.json)

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=...;Database=...;"
  },
  "JWT": {
    "Issuer": "http://localhost:5246",
    "Audience": "http://localhost:5246",
    "SigningKey": "your-secret-key"
  },
  "FMPKey": "your-api-key"
}
```

### Reading config values

```csharp
// Single value:
string fmpKey = builder.Configuration["FMPKey"];
string jwtIssuer = builder.Configuration["JWT:Issuer"];   // nested with ':'

// Connection string (special helper):
string connStr = builder.Configuration.GetConnectionString("DefaultConnection");
```

### Environment-specific config

```
appsettings.json                ← base config (always loaded)
appsettings.Development.json    ← overrides for dev (loaded when ASPNETCORE_ENVIRONMENT=Development)
appsettings.Production.json     ← overrides for prod
```

`.NET automatically merges these` — Development values override base values. Like having `.env.development` override `.env`.

---

## 16. HttpClient — Calling External APIs

```csharp
// Registration in Program.cs (creates a managed HttpClient pool):
builder.Services.AddHttpClient<IFMPService, FMPService>();

// Usage in FMPService (HttpClient injected via constructor):
public class FMPService : IFMPService
{
    private HttpClient _httpClient;

    public async Task<Stock> FindStockBySymbolAsync(string symbol)
    {
        var result = await _httpClient.GetAsync($"https://api.example.com/stock/{symbol}");
        if (result.IsSuccessStatusCode)
        {
            var json = await result.Content.ReadAsStringAsync();
            var data = JsonConvert.DeserializeObject<FMPStock[]>(json);
            return data[0].ToStockFromFMP();
        }
        return null;
    }
}
```

**Important:** NEVER create `new HttpClient()` per request. Use `AddHttpClient<>()` — .NET manages connection pooling and DNS resolution. Creating HttpClient per request causes socket exhaustion.

---

## 17. Swagger / OpenAPI

Swagger auto-generates interactive API documentation at `/swagger`.

- All controllers and their endpoints are listed
- You can test endpoints directly from the browser
- JWT auth is supported via the "Authorize" button

```csharp
// Enabled in Program.cs:
builder.Services.AddSwaggerGen();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
```

Like having Postman built into your API, auto-generated from your code.

---

## 18. Error Handling

### Controller-level (this project's approach)

```csharp
try
{
    var user = await _userManager.CreateAsync(appUser, password);
    if (user.Succeeded) return Ok(new NewUserDto { ... });
    return StatusCode(500, user.Errors);
}
catch (Exception e)
{
    return StatusCode(500, e);
}
```

### Global exception handling (production approach)

```csharp
// In Program.cs — catches ALL unhandled exceptions:
app.UseExceptionHandler("/error");

// Or custom middleware:
app.Use(async (context, next) =>
{
    try { await next(); }
    catch (Exception ex)
    {
        context.Response.StatusCode = 500;
        await context.Response.WriteAsJsonAsync(new { error = ex.Message });
    }
});
```

---

## 19. NuGet — Package Management

NuGet is .NET's npm.

| npm | NuGet |
|---|---|
| `npm install express` | `dotnet add package PackageName` |
| `npm uninstall express` | `dotnet remove package PackageName` |
| `package.json` | `.csproj` file |
| `node_modules/` | `~/.nuget/packages/` (global cache) |
| `npm install` (restore) | `dotnet restore` (auto on build) |
| `npmjs.com` | `nuget.org` |

### Packages in this project

| Package | Purpose | npm equivalent |
|---|---|---|
| `Microsoft.EntityFrameworkCore.SqlServer` | SQL Server ORM | `sequelize` + `tedious` |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | User auth system | `passport` + `bcrypt` |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | JWT middleware | `passport-jwt` |
| `Newtonsoft.Json` | JSON serialization | built into Node |
| `Swashbuckle.AspNetCore` | Swagger UI | `swagger-ui-express` |

---

## 20. CLI Commands Cheat Sheet

### Build & Run

```bash
dotnet new webapi                  # create new API project (like npx express-generator)
dotnet restore                     # install packages (npm install)
dotnet build                       # compile (tsc)
dotnet run                         # start server (node app.js)
dotnet watch run                   # start with hot reload (nodemon)
dotnet publish                     # build for production (npm run build)
```

### Packages

```bash
dotnet add package PackageName     # npm install package
dotnet remove package PackageName  # npm uninstall package
dotnet list package                # npm list
```

### Entity Framework

```bash
dotnet ef migrations add Name      # create migration
dotnet ef database update          # apply migrations
dotnet ef migrations remove        # remove last migration
dotnet ef database drop            # drop the database
```

### Tools

```bash
dotnet tool install --global dotnet-ef    # install EF CLI (npm install -g)
dotnet tool list --global                  # list global tools
```

---

## 21. Architecture Diagram

```
┌─────────────────────────────────────────────────────────┐
│                     React Frontend                       │
│  (TypeScript, Tailwind, Axios)                          │
│  localhost:3000                                          │
└──────────────────────┬──────────────────────────────────┘
                       │ HTTP (JSON + JWT)
                       ▼
┌─────────────────────────────────────────────────────────┐
│                  ASP.NET Core API                        │
│                                                         │
│  ┌─────────────┐    ┌──────────────┐    ┌────────────┐ │
│  │ Controllers  │───▶│  Interfaces  │◀───│   DI       │ │
│  │ (Routes)     │    │  (Contracts) │    │ Container  │ │
│  └──────┬──────┘    └──────┬───────┘    └────────────┘ │
│         │                  │                            │
│         ▼                  ▼                            │
│  ┌─────────────┐    ┌──────────────┐                   │
│  │   Mappers    │    │ Repositories │                   │
│  │ (DTO↔Model)  │    │ (Data Access)│                   │
│  └─────────────┘    └──────┬───────┘                   │
│                            │                            │
│                    ┌───────▼────────┐                   │
│                    │  DbContext     │                   │
│                    │  (EF Core)     │                   │
│                    └───────┬────────┘                   │
│                            │                            │
│  ┌─────────────┐           │          ┌──────────────┐ │
│  │  Identity    │           │          │  Services    │ │
│  │ (Auth/Users) │           │          │ (Token, FMP) │ │
│  └─────────────┘           │          └──────────────┘ │
└────────────────────────────┼────────────────────────────┘
                             │ SQL
                             ▼
                    ┌─────────────────┐
                    │   SQL Server    │
                    │  (Azure SQL)    │
                    └─────────────────┘
```

### Request lifecycle

```
1. HTTP request arrives
2. Middleware pipeline runs (CORS → Auth → etc.)
3. Router matches URL to controller method
4. DI creates controller + injects dependencies
5. Model binding maps request data to parameters
6. Validation runs on DTOs
7. Controller calls repository via interface
8. Repository queries DB via EF Core
9. Results mapped from Models → DTOs via Mappers
10. Controller returns IActionResult (Ok, NotFound, etc.)
11. Response serialized to JSON and sent back
```
