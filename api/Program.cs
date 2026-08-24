using api.Data;
using api.Interfaces;
using api.Models;
using api.Repository;
using api.Service;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

// ===========================================
// PHASE 1: SERVICE REGISTRATION (DI Container)
// Node equivalent: setting up requires/imports and config in app.js before app.listen()
// Everything registered here can be "injected" into constructors of controllers/services.
// ===========================================

var builder = WebApplication.CreateBuilder(args);

// Enables [ApiController] attribute and controller-based routing (like Express Router)
builder.Services.AddControllers();
// Adds endpoint metadata for Swagger to discover
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Swagger config: adds a "Bearer" auth button in the Swagger UI so you can test
// authenticated endpoints by pasting a JWT token (like Postman's auth header)
builder.Services.AddSwaggerGen(option =>
{
    option.SwaggerDoc("v1", new OpenApiInfo { Title = "Demo API", Version = "v1" });
    option.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "Please enter a valid token",
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        BearerFormat = "JWT",
        Scheme = "Bearer"
    });
    option.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type=ReferenceType.SecurityScheme,
                    Id="Bearer"
                }
            },
            new string[]{}
        }
    });
});

// Configure JSON serializer to ignore circular references.
// Without this, serializing Stock→Comments→Stock would infinite-loop.
// Node equivalent: you'd handle this manually or use a .toJSON() method.
builder.Services.AddControllers().AddNewtonsoftJson(options =>
{
    options.SerializerSettings.ReferenceLoopHandling = Newtonsoft.Json.ReferenceLoopHandling.Ignore;
});

// Register Entity Framework Core with SQL Server provider.
// Node equivalent: mongoose.connect(connectionString) or new Sequelize(connectionString)
// Reads "DefaultConnection" from appsettings.json → ConnectionStrings section.
builder.Services.AddDbContext<ApplicationDBContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});

// ASP.NET Identity: built-in user management system (like Passport.js + bcrypt combined).
// Handles user creation, password hashing, role assignment, and login validation.
// Password rules are configured here — all enforced automatically on registration.
builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredLength = 12;
})
// Tells Identity to store users/roles in our EF Core database
.AddEntityFrameworkStores<ApplicationDBContext>();

// JWT Authentication setup (like passport-jwt strategy in Node).
// Sets JWT Bearer as the default auth scheme for ALL auth operations.
// When a request hits an [Authorize] endpoint, this middleware reads the
// "Authorization: Bearer <token>" header and validates the token.
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme =
    options.DefaultChallengeScheme =
    options.DefaultForbidScheme =
    options.DefaultScheme =
    options.DefaultSignInScheme =
    options.DefaultSignOutScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    // These rules define what makes a JWT "valid" — must match what TokenService creates
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["JWT:Issuer"],
        ValidateAudience = true,
        ValidAudience = builder.Configuration["JWT:Audience"],
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(
            System.Text.Encoding.UTF8.GetBytes(builder.Configuration["JWT:SigningKey"])
        )
    };
});

// Dependency Injection: register interfaces → implementations.
// AddScoped = one instance per HTTP request (most common for DB-related services).
// Node equivalent: there's no DI — you'd just require() the module directly.
// The benefit: controllers depend on interfaces (contracts), not concrete classes,
// making it easy to swap implementations (e.g., mock repo for testing).
builder.Services.AddScoped<IStockRepository, StockRepository>();
builder.Services.AddScoped<ICommentRepository, CommentRepository>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IPortfolioRepository, PortfolioRepository>();
builder.Services.AddScoped<IFMPService, FMPService>();
// AddHttpClient: registers FMPService AND gives it a managed HttpClient instance.
// Node equivalent: creating an axios instance with defaults for an external API.
builder.Services.AddHttpClient<IFMPService, FMPService>();


// ===========================================
// PHASE 2: MIDDLEWARE PIPELINE (Request Processing)
// Node equivalent: app.use() calls in Express — ORDER MATTERS here too!
// Each request flows through these middlewares top-to-bottom.
// ===========================================

var app = builder.Build();

// Only enable Swagger UI in development (visit /swagger to see API docs)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Redirects HTTP requests to HTTPS (will warn if no HTTPS port is configured)
app.UseHttpsRedirection();

// CORS: allow the React frontend to call this API from a different port.
// Node equivalent: app.use(cors({ origin: true, credentials: true }))
app.UseCors(x => x
     .AllowAnyMethod()
     .AllowAnyHeader()
     .AllowCredentials()
      //.WithOrigins("https://localhost:44351))
      .SetIsOriginAllowed(origin => true));

// Authentication MUST come before Authorization (reads JWT from header first,
// then authorization checks if the user has permission).
// Node equivalent: app.use(passport.initialize()) then your auth middleware
app.UseAuthentication();
app.UseAuthorization();

// Maps controller classes to routes. Without this, no endpoints are reachable.
// Node equivalent: app.use("/api/stock", stockRouter) — but automatic from attributes.
app.MapControllers();

// Starts the web server (like app.listen(port) in Express)
app.Run();

