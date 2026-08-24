# FinShark — Full Project Notes (Node.js → .NET)

## What is this app?

A **stock portfolio tracker** with user auth. Users can register/login, browse stocks, leave comments on stocks, and manage a personal portfolio. It pulls live stock data from the [Financial Modeling Prep API](https://financialmodelingprep.com/).

**Stack:** ASP.NET Core 8 (C#) backend + React (TypeScript) frontend + SQL Server database.

---

## 1. Project Structure — Node.js ↔ .NET Mental Map

| Node/Express concept | .NET equivalent in this project | File(s) |
|---|---|---|
| `app.js` / `server.js` | `Program.cs` — single entry point | `api/Program.cs` |
| `package.json` | `api.csproj` — NuGet packages, target framework | `api/api.csproj` |
| `npm install` | `dotnet restore` | auto on build |
| Express Router files | Controller classes | `api/Controllers/` |
| `app.get("/api/stock", ...)` | `[HttpGet]` on a method inside `[Route("api/stock")]` class | `StockController.cs` |
| Mongoose/Sequelize models | EF Core Model classes | `api/Models/` |
| Mongoose schema | Data annotations + Fluent API in DbContext | `Stock.cs`, `ApplicationDBContext.cs` |
| `req.body`, `req.params`, `req.query` | `[FromBody]`, `[FromRoute]`, `[FromQuery]` | Controllers |
| Middleware (`app.use(...)`) | `app.UseAuthentication()`, `app.UseCors(...)` etc. | `Program.cs` |
| `.env` file | `appsettings.json` | `api/appsettings.json` |
| `process.env.JWT_SECRET` | `builder.Configuration["JWT:SigningKey"]` | `Program.cs` |
| `jsonwebtoken` package | Built-in `System.IdentityModel.Tokens.Jwt` | `TokenService.cs` |
| Passport.js | ASP.NET Identity + JWT Bearer auth | `Program.cs` |
| `bcrypt` | Built into ASP.NET Identity (`UserManager`) | `AccountController.cs` |
| `axios` (server-side HTTP calls) | `HttpClient` (injected via DI) | `FMPService.cs` |

---

## 2. `Program.cs` — The App Entry Point

In Node you have `app.js` where you set up Express, middleware, routes. In .NET 8, **everything** lives in `Program.cs`. There's no separate `Startup.cs` (minimal hosting model).

### The two phases

```
Phase 1: builder.Services.Add___()   →   "Register services" (DI container setup)
Phase 2: app.Use___() / app.Map___() →   "Configure middleware pipeline"
```

### What's registered in this project

| Code | What it does | Node equivalent |
|---|---|---|
| `AddControllers()` | Enables controller-based routing | `app.use(express.json())` + route files |
| `AddSwaggerGen(...)` | Auto-generates API docs at `/swagger` | `swagger-jsdoc` + `swagger-ui-express` |
| `AddNewtonsoftJson(...)` | JSON serializer config (handles circular refs) | Express default JSON with circular ref handling |
| `AddDbContext<ApplicationDBContext>(...)` | Registers EF Core with SQL Server | `mongoose.connect(...)` or Sequelize init |
| `AddIdentity<AppUser, IdentityRole>(...)` | User management + password hashing + roles | Passport.js + bcrypt + role middleware |
| `AddAuthentication(...).AddJwtBearer(...)` | JWT token validation middleware | `passport-jwt` strategy |
| `AddScoped<IStockRepository, StockRepository>()` | Dependency Injection registration | No direct equivalent — Node devs just `require()` |

### Middleware pipeline order matters (just like Express)

```
1. UseHttpsRedirection()   — redirects HTTP → HTTPS
2. UseCors(...)            — allows cross-origin requests
3. UseAuthentication()     — reads JWT from header
4. UseAuthorization()      — checks [Authorize] attributes
5. MapControllers()        — routes to controller methods
```

---

## 3. Dependency Injection (DI) — The Biggest .NET Concept for Node Devs

In Node, you just `require` or `import` a module and use it. In .NET, you:

1. **Define an interface** (contract): `IStockRepository.cs`
2. **Implement it**: `StockRepository.cs`
3. **Register it** in `Program.cs`: `builder.Services.AddScoped<IStockRepository, StockRepository>()`
4. **Inject it** via constructor:

```csharp
public StockController(IStockRepository stockRepo)
// .NET gives you the instance automatically
```

**Why?** Testability (swap real DB for mock), loose coupling, lifetime management.

### Lifetimes

| Lifetime | Meaning | When to use |
|---|---|---|
| `AddScoped` | One instance per HTTP request | Most common — repos, services |
| `AddSingleton` | One instance for entire app lifetime | Config, caches |
| `AddTransient` | New instance every time it's requested | Lightweight, stateless services |

---

## 4. Models (like Mongoose Schemas)

Located in `api/Models/`. These are **plain C# classes** that EF Core maps to database tables.

### Stock.cs

```csharp
[Table("Stocks")]
public class Stock
{
    public int Id { get; set; }                    // Auto primary key (convention)
    public string Symbol { get; set; }
    public string CompanyName { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal Purchase { get; set; }          // SQL column type precision
    [Column(TypeName = "decimal(18,2)")]
    public decimal LastDiv { get; set; }
    public string Industry { get; set; }
    public long MarketCap { get; set; }

    public List<Comment> Comments { get; set; }    // Navigation property (one-to-many)
    public List<Portfolio> Portfolios { get; set; } // Navigation property
}
```

- `[Table("Stocks")]` — forces table name (like Mongoose `collection` option)
- `public int Id { get; set; }` — EF Core auto-makes this the primary key (convention: property named `Id`)
- `public List<Comment> Comments` — **navigation property** = one-to-many relationship. In Mongoose you'd use `populate()`, here EF Core uses `.Include()`

### Comment.cs

```csharp
[Table("Comments")]
public class Comment
{
    public int Id { get; set; }
    public string Title { get; set; }
    public string Content { get; set; }
    public DateTime CreatedOn { get; set; } = DateTime.Now;
    public int? StockId { get; set; }          // FK to Stock (? = nullable)
    public Stock? Stock { get; set; }          // Nav property back to parent
    public string AppUserId { get; set; }      // FK to user
    public AppUser AppUser { get; set; }       // Nav property to user
}
```

### Portfolio.cs — Join table (many-to-many)

```csharp
[Table("Portfolios")]
public class Portfolio
{
    public string AppUserId { get; set; }
    public int StockId { get; set; }
    public AppUser AppUser { get; set; }
    public Stock Stock { get; set; }
}
```

Composite key configured in DbContext: `x.HasKey(p => new { p.AppUserId, p.StockId })`

### AppUser.cs

```csharp
public class AppUser : IdentityUser
{
    public List<Portfolio> Portfolios { get; set; } = new List<Portfolio>();
}
```

Extends `IdentityUser` — gets `Id`, `UserName`, `Email`, `PasswordHash` etc. for free. Like extending a Passport user model.

---

## 5. DTOs — Data Transfer Objects (like request/response schemas)

In Node, you might validate with Joi/Zod and return raw objects. In .NET, you create separate **DTO classes** to control what goes in/out of your API.

### Why not return the Model directly?

- **Security:** hides fields like `PasswordHash`
- **Control:** reshape data (e.g., flatten nested objects)
- **Validation:** DTOs have `[Required]`, `[MaxLength]`, `[Range]` attributes

### Pattern in this project

| DTO | Purpose | Node equivalent |
|---|---|---|
| `CreateStockRequestDto` | Input for POST /api/stock | Joi/Zod schema for req.body |
| `UpdateStockRequestDto` | Input for PUT /api/stock/:id | Same but for update |
| `StockDto` | Output — what GET returns | The object you'd `res.json(...)` |
| `FMPStock` | Deserialization target for external API | TypeScript interface for axios response |
| `LoginDto` | Input for login (username + password) | Login request body schema |
| `RegisterDto` | Input for registration | Register request body schema |
| `NewUserDto` | Output after login/register (user + token) | Auth response shape |
| `CommentDto` | Output for comments | Comment response shape |
| `CreateCommentDto` | Input for creating comments | Comment creation schema |

### Validation annotations example (CreateStockRequestDto)

```csharp
[Required]
[MaxLength(10, ErrorMessage = "Symbol cannot be over 10 characters")]
public string Symbol { get; set; }

[Required]
[Range(1, 1000000000)]
public decimal Purchase { get; set; }
```

These are checked automatically by `[ApiController]`. The `if (!ModelState.IsValid) return BadRequest(ModelState)` in controllers is explicit but technically redundant with `[ApiController]`.

---

## 6. Mappers — Model ↔ DTO Conversion

Located in `api/Mappers/`. These are **C# extension methods** — a way to "add" methods to existing classes.

```csharp
public static StockDto ToStockDto(this Stock stockModel)
//                                ^^^^ "this" = extension method on Stock type
```

This lets you write: `stock.ToStockDto()` — reads like natural English.

In Node, you'd do: `toStockDto(stock)` or a `.map()` transform.

### Three stock mappers

| Method | Direction | Purpose |
|---|---|---|
| `ToStockDto()` | Stock → StockDto | For API responses |
| `ToStockFromCreateDTO()` | CreateStockRequestDto → Stock | For DB insert |
| `ToStockFromFMP()` | FMPStock → Stock | External API data → internal model |

### Comment mappers

| Method | Direction | Purpose |
|---|---|---|
| `ToCommentDto()` | Comment → CommentDto | For API responses |
| `ToCommentFromCreate()` | CreateCommentDto → Comment | For DB insert |
| `ToCommentFromUpdate()` | UpdateCommentRequestDto → Comment | For DB update |

---

## 7. Controllers (like Express Route Handlers)

### Key attributes

| Attribute | Meaning | Express equivalent |
|---|---|---|
| `[Route("api/stock")]` | Base URL prefix | `router = express.Router(); app.use("/api/stock", router)` |
| `[ApiController]` | Enables auto model validation, auto 400s | Express validation middleware |
| `[HttpGet]` | GET method | `router.get("/", ...)` |
| `[HttpGet("{id:int}")]` | GET with route param + type constraint | `router.get("/:id", ...)` with parseInt |
| `[HttpPost]` | POST method | `router.post("/", ...)` |
| `[Authorize]` | Requires valid JWT | `authMiddleware` on a route |
| `[FromBody]` | Deserialize from request body | `req.body` |
| `[FromRoute]` | Get from URL segment | `req.params` |
| `[FromQuery]` | Get from query string | `req.query` |

### Return types — `IActionResult`

| .NET | HTTP Status | Express equivalent |
|---|---|---|
| `Ok(data)` | 200 | `res.status(200).json(data)` |
| `NotFound()` | 404 | `res.status(404).send()` |
| `BadRequest(ModelState)` | 400 | `res.status(400).json(errors)` |
| `CreatedAtAction(...)` | 201 + Location header | `res.status(201).json(...)` |
| `NoContent()` | 204 | `res.status(204).send()` |
| `Unauthorized(...)` | 401 | `res.status(401).json(msg)` |
| `StatusCode(500, ...)` | 500 | `res.status(500).json(err)` |

### Controllers in this project

#### StockController — `api/stock`

| Method | Route | Auth? | Description |
|---|---|---|---|
| `GetAll()` | GET `/api/stock` | Yes | List all stocks (filtered, sorted, paginated via `QueryObject`) |
| `GetById()` | GET `/api/stock/{id}` | No | Get single stock by ID |
| `Create()` | POST `/api/stock` | No | Create a stock |
| `Update()` | PUT `/api/stock/{id}` | No | Update a stock |
| `Delete()` | DELETE `/api/stock/{id}` | No | Delete a stock |

#### CommentController — `api/comment`

| Method | Route | Auth? | Description |
|---|---|---|---|
| `GetAll()` | GET `/api/comment` | Yes | List comments (filter by stock symbol) |
| `GetById()` | GET `/api/comment/{id}` | No | Get single comment |
| `Create()` | POST `/api/comment/{symbol}` | No | Create comment on stock (auto-creates stock from FMP if missing) |
| `Update()` | PUT `/api/comment/{id}` | No | Update comment |
| `Delete()` | DELETE `/api/comment/{id}` | No | Delete comment |

#### PortfolioController — `api/portfolio` (all endpoints require auth)

| Method | Route | Description |
|---|---|---|
| `GetUserPortfolio()` | GET `/api/portfolio` | Get logged-in user's portfolio |
| `AddPortfolio()` | POST `/api/portfolio?symbol=AAPL` | Add stock to portfolio |
| `DeletePortfolio()` | DELETE `/api/portfolio?symbol=AAPL` | Remove stock from portfolio |

#### AccountController — `api/account`

| Method | Route | Description |
|---|---|---|
| `Login()` | POST `/api/account/login` | Validate credentials, return JWT |
| `Register()` | POST `/api/account/register` | Create user, assign "User" role, return JWT |

---

## 8. Repository Pattern (like a DAO/Service layer)

In Node, you might put DB queries directly in route handlers or in a service file. This project uses the **Repository Pattern**: an abstraction layer between controllers and the database.

### Flow

```
Controller → Interface → Repository → EF Core (DbContext) → SQL Server
```

### StockRepository methods

| Method | What it does | EF Core / LINQ |
|---|---|---|
| `GetAllAsync(query)` | Filtered, sorted, paginated list | `.Where().OrderBy().Skip().Take().ToListAsync()` |
| `GetByIdAsync(id)` | Single stock with comments | `.Include(c => c.Comments).FirstOrDefaultAsync(i => i.Id == id)` |
| `GetBySymbolAsync(symbol)` | Find by ticker symbol | `.FirstOrDefaultAsync(s => s.Symbol == symbol)` |
| `CreateAsync(stock)` | Insert | `_context.Stocks.AddAsync(stock); SaveChangesAsync()` |
| `UpdateAsync(id, dto)` | Update | Find existing → mutate props → `SaveChangesAsync()` |
| `DeleteAsync(id)` | Delete | `_context.Stocks.Remove(stock); SaveChangesAsync()` |
| `StockExists(id)` | Check existence | `_context.Stocks.AnyAsync(s => s.Id == id)` |

### Key EF Core concepts for Node devs

| EF Core | Node/Mongoose equivalent | What it does |
|---|---|---|
| `.Include(c => c.Comments)` | `.populate("comments")` | Eagerly loads related data |
| `.ThenInclude(a => a.AppUser)` | Nested populate | Loads nested relations |
| `.AsQueryable()` | Chaining query builder | Builds query in memory, doesn't execute yet |
| `.ToListAsync()` | `.exec()` / `await` | Actually executes the query |
| `SaveChangesAsync()` | `.save()` | Flushes all pending changes to DB |
| Change tracking | N/A | EF auto-detects modified properties and generates UPDATE SQL |

---

## 9. Authentication & Authorization

### ASP.NET Identity (built-in, no npm package needed)

| Service | What it does | Node equivalent |
|---|---|---|
| `UserManager<AppUser>` | Create users, find by name, add to roles | User service with bcrypt |
| `SignInManager<AppUser>` | Check passwords | `bcrypt.compare()` |
| `RoleManager` | Manage roles | Custom role middleware |

### JWT flow (same concept as Node `jsonwebtoken`)

```
1. User POSTs to /api/account/login
2. AccountController validates via SignInManager
3. TokenService creates JWT with claims (email, givenName)
4. Token returned in response body
5. Frontend stores in localStorage, sends as "Authorization: Bearer <token>"
6. [Authorize] attribute triggers JWT validation middleware
```

### TokenService.cs — How the JWT is created

```csharp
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
```

### Getting the current user from JWT

`ClaimsExtensions.cs` provides `User.GetUsername()` — extracts the `givenName` claim from the JWT.

In Node: `req.user.username` from Passport.

---

## 10. Entity Framework Core (EF Core) — The ORM

Like **Sequelize** or **Prisma** for Node. Maps C# classes to SQL tables.

### ApplicationDBContext.cs

```csharp
public class ApplicationDBContext : IdentityDbContext<AppUser>
{
    public DbSet<Stock> Stocks { get; set; }      // Stocks table
    public DbSet<Comment> Comments { get; set; }   // Comments table
    public DbSet<Portfolio> Portfolios { get; set; } // Portfolios table
}
```

- Extends `IdentityDbContext<AppUser>` — includes all Identity tables (Users, Roles, etc.)
- `DbSet<T>` = a table you can query
- `OnModelCreating()` — Fluent API for relationships and seeding

### Fluent API relationships (like Sequelize associations)

```csharp
// Composite primary key
builder.Entity<Portfolio>(x => x.HasKey(p => new { p.AppUserId, p.StockId }));

// One-to-many: User has many Portfolios
builder.Entity<Portfolio>()
    .HasOne(u => u.AppUser)
    .WithMany(u => u.Portfolios)
    .HasForeignKey(p => p.AppUserId);

// One-to-many: Stock has many Portfolios
builder.Entity<Portfolio>()
    .HasOne(u => u.Stock)
    .WithMany(u => u.Portfolios)
    .HasForeignKey(p => p.StockId);
```

### Migrations (like Sequelize/Prisma migrations)

```bash
dotnet ef migrations add MigrationName   # Generate migration from model changes
dotnet ef database update                # Apply to DB ("npx prisma migrate deploy")
```

Existing migrations:
1. `init` — Stock + Comment tables
2. `Identity` — ASP.NET Identity tables (Users, Roles, Claims, etc.)
3. `SeedRole` — Seeds "Admin" and "User" roles

---

## 11. External API Integration — FMPService

`FMPService.cs` calls the Financial Modeling Prep API to look up stocks by symbol.

```csharp
var result = await _httpClient.GetAsync(
    $"https://financialmodelingprep.com/api/v3/profile/{symbol}?apikey={_config["FMPKey"]}"
);
var content = await result.Content.ReadAsStringAsync();
var tasks = JsonConvert.DeserializeObject<FMPStock[]>(content);
return tasks[0].ToStockFromFMP();
```

- Uses `HttpClient` injected via DI (registered with `AddHttpClient<IFMPService, FMPService>()`)
- In Node you'd use `axios` or `fetch` — same concept
- Deserializes JSON into `FMPStock[]`, converts to internal `Stock` model via mapper

**Used by:** CommentController and PortfolioController — when a user references a stock symbol not in the DB, it auto-fetches from FMP and creates it.

---

## 12. Frontend (React + TypeScript)

Standard Create React App with TypeScript + Tailwind CSS.

### Architecture

| File/Folder | Purpose |
|---|---|
| `src/api.tsx` | Direct calls to FMP API (search, profile, financials) |
| `src/Services/AuthService.tsx` | Calls .NET backend for login/register |
| `src/Services/PortfolioService.tsx` | Calls backend portfolio endpoints |
| `src/Services/CommentService.tsx` | Calls backend comment endpoints |
| `src/Context/useAuth.tsx` | React Context for auth state |

### Auth flow (frontend side)

1. User logs in → `AuthService.loginAPI()` calls `POST /api/account/login`
2. Response contains `{ userName, email, token }`
3. Token stored in `localStorage`
4. `axios.defaults.headers.common["Authorization"] = "Bearer " + token` — all future requests include JWT
5. On page load, `useAuth` checks localStorage and restores session

### Backend base URL

Hardcoded in service files: `http://localhost:5167/api/`

---

## 13. Query Objects — Filtering, Sorting, Pagination

### QueryObject (for stocks)

```csharp
public class QueryObject
{
    public string? Symbol { get; set; } = null;
    public string? CompanyName { get; set; } = null;
    public string? SortBy { get; set; } = null;
    public bool IsDecsending { get; set; } = false;
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
```

Used with `[FromQuery]` — ASP.NET auto-binds query string params to this object.

Example request: `GET /api/stock?Symbol=AAPL&SortBy=Symbol&IsDecsending=true&PageNumber=1&PageSize=10`

### How pagination works in the repository

```csharp
var skipNumber = (query.PageNumber - 1) * query.PageSize;
return await stocks.Skip(skipNumber).Take(query.PageSize).ToListAsync();
```

This is the same `OFFSET/LIMIT` concept from SQL or Mongoose's `.skip().limit()`.

---

## 14. Key Patterns Summary

| Pattern | Where | Purpose |
|---|---|---|
| **Repository Pattern** | `Interfaces/` + `Repository/` | Abstracts DB access from controllers |
| **DTO Pattern** | `Dtos/` | Separates API shape from DB shape |
| **Extension Methods** | `Mappers/`, `Extensions/` | Model↔DTO conversion as chainable methods |
| **Dependency Injection** | `Program.cs` + constructors | Loose coupling, testability |
| **Code-First Migrations** | `Migrations/` | DB schema versioning from C# models |
| **Claims-based Auth** | JWT + `ClaimsExtensions` | User identity from token claims |

---

## 15. Configuration — appsettings.json

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=...;Database=...;..."
  },
  "FMPKey": "your-financial-modeling-prep-api-key",
  "JWT": {
    "Issuer": "http://localhost:5246",
    "Audience": "http://localhost:5246",
    "SigningKey": "your-secret-key-here"
  }
}
```

Access in code: `builder.Configuration["JWT:SigningKey"]` or `builder.Configuration.GetConnectionString("DefaultConnection")`

Node equivalent: `process.env.JWT_SECRET` from `.env` file.

---

## 16. How to Run

```bash
# Backend
cd api
dotnet ef database update     # Apply migrations to DB
dotnet watch run              # Hot-reload dev server (like nodemon)

# Frontend
cd frontend
npm install
npm start                     # CRA dev server on :3000
```

---

## 17. Quick Reference — Node.js ↔ .NET Commands

| Node.js | .NET |
|---|---|
| `npm init` | `dotnet new webapi` |
| `npm install express` | `dotnet add package PackageName` |
| `npm start` / `nodemon` | `dotnet run` / `dotnet watch run` |
| `npx sequelize db:migrate` | `dotnet ef database update` |
| `npm test` | `dotnet test` |
| `npm run build` | `dotnet publish` |

---

## 18. Folder Structure Cheat Sheet

```
api/
├── Controllers/          # Route handlers (like Express routers)
│   ├── AccountController.cs
│   ├── CommentController.cs
│   ├── PortfolioController.cs
│   └── StockController.cs
├── Data/
│   └── ApplicationDBContext.cs   # DB context (like mongoose connection + schemas)
├── Dtos/                 # Request/response shapes (like Joi/Zod schemas)
│   ├── Account/
│   ├── Comment/
│   └── Stock/
├── Extensions/
│   └── ClaimsExtensions.cs       # Helper to extract user from JWT
├── Helpers/
│   ├── QueryObject.cs            # Query params for filtering/sorting/paging
│   └── CommentQueryObject.cs
├── Interfaces/           # Contracts for DI (no Node equivalent)
├── Mappers/              # Model ↔ DTO converters
├── Migrations/           # DB migration files (auto-generated)
├── Models/               # DB entities (like Mongoose schemas)
├── Repository/           # DB access layer (like DAOs/services)
├── Service/              # Business logic services
│   ├── TokenService.cs           # JWT creation
│   └── FMPService.cs             # External API client
├── Program.cs            # Entry point (app.js equivalent)
├── api.csproj            # Dependencies (package.json equivalent)
└── appsettings.json      # Config (.env equivalent)
```
