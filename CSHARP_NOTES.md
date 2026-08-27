# C# Language Guide — From Zero to Productive

> Written for developers who know JavaScript/TypeScript and want to understand C# properly, not just copy-paste it.

---

## Table of Contents

1. [The Mental Shift](#1-the-mental-shift)
2. [Variables and Types](#2-variables-and-types)
3. [Value Types vs Reference Types](#3-value-types-vs-reference-types)
4. [Strings](#4-strings)
5. [Nullability — The ? Operator](#5-nullability--the--operator)
6. [Collections](#6-collections)
7. [Classes and Objects](#7-classes-and-objects)
8. [Properties — Not Just Fields](#8-properties--not-just-fields)
9. [Access Modifiers](#9-access-modifiers)
10. [Constructors](#10-constructors)
11. [Interfaces](#11-interfaces)
12. [Inheritance](#12-inheritance)
13. [Static Classes and Extension Methods](#13-static-classes-and-extension-methods)
14. [Generics](#14-generics)
15. [Lambda Expressions](#15-lambda-expressions)
16. [LINQ — The Superpower](#16-linq--the-superpower)
17. [Async/Await and Tasks](#17-asyncawait-and-tasks)
18. [Namespaces](#18-namespaces)
19. [Attributes (Decorators)](#19-attributes-decorators)
20. [Records](#20-records)
21. [Pattern Matching](#21-pattern-matching)
22. [Common Gotchas](#22-common-gotchas)
23. [Quick Reference Card](#23-quick-reference-card)

---

## 1. The Mental Shift

C# is **statically typed** and **compiled**. This means:

- Every variable has a type known at compile time (not at runtime like JS)
- The compiler catches type errors BEFORE your code runs
- No `undefined`, no `"5" + 3 = "53"` surprises
- You trade flexibility for safety and performance

```
JavaScript: "I'll figure out what type this is when I run it"
C#:         "I know what type this is before I run anything"
```

C# is also **object-oriented first**. Everything lives inside a class (or struct/record). There are no free-floating functions like in JS — every method belongs to a type.

---

## 2. Variables and Types

### Declaration

```csharp
// Explicit type
int age = 25;
string name = "Pranjal";
bool isActive = true;
decimal price = 99.99m;     // 'm' suffix = decimal literal (for money/precision)
double ratio = 3.14;        // floating point (less precise than decimal)

// var = inferred type (like 'let' but the TYPE is inferred, not the mutability)
var count = 10;              // compiler knows this is int
var message = "hello";       // compiler knows this is string
```

### JS ↔ C# Type Map

| JavaScript | C# | Notes |
|---|---|---|
| `number` | `int`, `long`, `double`, `decimal` | C# has specific numeric types |
| `string` | `string` | Immutable in both |
| `boolean` | `bool` | |
| `null` / `undefined` | `null` | C# has no `undefined` |
| `object` / `{}` | `object` or specific class | C# objects are strongly typed |
| `any` | `dynamic` | Avoid — defeats the purpose of C# |
| `Array` | `List<T>`, `T[]` | C# arrays are fixed-size; use List for dynamic |
| `Date` | `DateTime`, `DateOnly` | |

### The `var` keyword

`var` does NOT mean "untyped" like JS `var`. It means "compiler, figure out the type for me":

```csharp
var x = 10;       // x is int — period. You can't later do x = "hello"
var list = new List<string>();  // list is List<string>, forever

// var is just syntactic sugar — these two lines are IDENTICAL:
List<string> names = new List<string>();
var names = new List<string>();
```

**When to use `var`:** when the type is obvious from the right side. Don't use it when it makes the code harder to read.

---

## 3. Value Types vs Reference Types

This is THE most important concept that JS doesn't have.

```csharp
// VALUE TYPES: stored directly on the stack. Copying = making a new copy.
int a = 5;
int b = a;     // b is a COPY of a
b = 10;        // a is still 5

// REFERENCE TYPES: stored on the heap. Variable holds a pointer/reference.
List<int> list1 = new List<int> { 1, 2, 3 };
List<int> list2 = list1;    // list2 points to the SAME list
list2.Add(4);               // list1 also has 4 now!
```

| Value Types | Reference Types |
|---|---|
| `int`, `long`, `double`, `decimal` | `string` (special — immutable) |
| `bool`, `char` | `class` instances |
| `struct`, `enum` | `List<T>`, `Dictionary<K,V>` |
| `DateTime` | Arrays |

**Why it matters:** in JS, primitives work like value types and objects like reference types — same concept, but C# makes it explicit and extends it to custom types (structs).

---

## 4. Strings

```csharp
// String interpolation (like JS template literals)
string name = "Pranjal";
string greeting = $"Hello, {name}!";           // JS: `Hello, ${name}!`

// Multi-line (verbatim strings)
string query = @"SELECT *
                  FROM Stocks
                  WHERE Id = 1";               // JS: backtick multi-line

// String comparison
"hello" == "hello"                              // true (C# compares by VALUE for strings)
"Hello".Equals("hello", StringComparison.OrdinalIgnoreCase)  // true

// Common methods (same names as JS mostly)
"hello".ToUpper()                               // "HELLO"
"hello world".Contains("world")                 // true
"hello world".Split(" ")                        // ["hello", "world"]
string.IsNullOrWhiteSpace(input)                // checks null, "", and "   "
```

**Key difference from JS:** C# strings are immutable. Every "modification" creates a new string. For heavy string building, use `StringBuilder`.

---

## 5. Nullability — The `?` Operator

C# has a sophisticated null safety system. In JS, any variable can be `null` or `undefined`. In C#, you opt-in to nullability.

```csharp
// Non-nullable: CANNOT be null (compiler warns if you try)
string name = "hello";
// name = null;  // Warning: assigning null to non-nullable

// Nullable: CAN be null (the ? suffix)
string? maybeName = null;    // OK
int? maybeAge = null;        // OK — even value types can be nullable with ?

// Null-conditional operator (same as JS ?.)
string? upper = maybeName?.ToUpper();   // null if maybeName is null

// Null-coalescing operator (same as JS ??)
string displayName = maybeName ?? "Anonymous";

// Null-coalescing assignment (same as JS ??=)
maybeName ??= "Default";
```

### Real example from this project

```csharp
// Stock? means the return could be null (stock not found)
public async Task<Stock?> GetByIdAsync(int id)
{
    return await _context.Stocks.FirstOrDefaultAsync(i => i.Id == id);
    // FirstOrDefaultAsync returns null if no match — hence Stock?
}
```

---

## 6. Collections

### List — The Go-To (like JS Array)

```csharp
var numbers = new List<int> { 1, 2, 3, 4, 5 };
var names = new List<string>();

names.Add("Alice");                    // .push() in JS
names.AddRange(new[] { "Bob" });       // .push(...items)
string first = names[0];              // names[0]
int count = names.Count;              // .length (note: .Count not .Length)
names.Remove("Bob");                  // removes first match
names.Contains("Alice");             // .includes()

foreach (var name in names)           // for...of in JS
{
    Console.WriteLine(name);
}
```

### Dictionary — Like JS Object/Map

```csharp
var ages = new Dictionary<string, int>
{
    { "Alice", 25 },
    { "Bob", 30 }
};

ages["Charlie"] = 35;                          // add or update
int bobAge = ages["Bob"];                      // 30
bool hasAlice = ages.ContainsKey("Alice");     // "Alice" in ages

// Safe lookup (avoids KeyNotFoundException)
if (ages.TryGetValue("Dave", out int daveAge))
{
    Console.WriteLine(daveAge);
}
```

### Array — Fixed Size

```csharp
int[] nums = new int[5];           // fixed size of 5
int[] nums2 = { 1, 2, 3 };        // initialized
int len = nums2.Length;            // .Length (not .Count like List)
```

---

## 7. Classes and Objects

```csharp
public class Stock
{
    public string Symbol { get; set; }
    public decimal Price { get; set; }

    public string GetInfo()
    {
        return $"{Symbol}: ${Price}";
    }
}

// Creating instances:
var stock = new Stock();
stock.Symbol = "AAPL";

// Object initializer syntax (very common in C#):
var stock = new Stock
{
    Symbol = "AAPL",
    Price = 150.00m
};
```

---

## 8. Properties — Not Just Fields

In JS, class fields are just variables. In C#, **properties** have getters and setters built in.

```csharp
// Auto-property (most common — compiler generates backing field)
public string Symbol { get; set; }

// Read-only (can only be set in constructor)
public int Id { get; private set; }

// Default value
public DateTime CreatedOn { get; set; } = DateTime.Now;

// Computed (like JS getter — no backing field)
public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);

// Full property with custom logic (rare)
private string _name;
public string Name
{
    get { return _name; }
    set { _name = value.Trim(); }   // 'value' = the incoming value
}
```

---

## 9. Access Modifiers

| Modifier | Scope | JS Equivalent |
|---|---|---|
| `public` | Anywhere | Default in JS |
| `private` | Same class only | `#field` in JS |
| `protected` | Same class + subclasses | No JS equivalent |
| `internal` | Same project only | No JS equivalent |

**Convention:** fields are `private`, properties are `public`, helper methods are `private`.

### `readonly` keyword

```csharp
private readonly IStockRepository _stockRepo;
// Can ONLY be set in the constructor. After that, it's frozen.
// Used for all DI-injected dependencies.
```

---

## 10. Constructors

```csharp
public class StockController : ControllerBase
{
    private readonly IStockRepository _stockRepo;

    // Constructor — .NET creates the instance and injects dependencies automatically.
    public StockController(IStockRepository stockRepo)
    {
        _stockRepo = stockRepo;
    }
}
// JS equivalent: constructor(stockRepo) { this.stockRepo = stockRepo; }
// Key difference: you never call new StockController() yourself — the DI container does it.
```

---

## 11. Interfaces

Contracts that define WHAT methods exist but not HOW they work.

```csharp
// Interface (the contract):
public interface IStockRepository
{
    Task<List<Stock>> GetAllAsync(QueryObject query);
    Task<Stock?> GetByIdAsync(int id);
    Task<Stock> CreateAsync(Stock stockModel);
}

// Implementation (the actual code):
public class StockRepository : IStockRepository
{
    // MUST implement every method from the interface
    public async Task<List<Stock>> GetAllAsync(QueryObject query)
    {
        return await _context.Stocks.ToListAsync();
    }
    // ...
}
```

### Why?

1. **DI**: controller depends on `IStockRepository`, not `StockRepository` — swap implementation without changing controller
2. **Testing**: inject a mock that returns fake data
3. **Multiple implementations**: SQL repo, Mongo repo — same interface

**Convention:** prefix with `I` — `IStockRepository`, `ITokenService`

---

## 12. Inheritance

```csharp
// StockController inherits Ok(), NotFound(), BadRequest() from ControllerBase
public class StockController : ControllerBase { }

// AppUser inherits Id, UserName, Email, PasswordHash from IdentityUser
public class AppUser : IdentityUser
{
    public List<Portfolio> Portfolios { get; set; } = new List<Portfolio>();
}

// Calling parent constructor (JS: super(options))
public ApplicationDBContext(DbContextOptions opts) : base(opts) { }
```

---

## 13. Static Classes and Extension Methods

### Static — belongs to the type, no `new` needed

```csharp
public static class StockMappers
{
    public static StockDto ToStockDto(this Stock stockModel) { /* ... */ }
}
```

### Extension Methods — "add" methods to existing types

```csharp
//                              vvvv "this" = extends the Stock type
public static StockDto ToStockDto(this Stock stockModel)
{
    return new StockDto { Id = stockModel.Id, Symbol = stockModel.Symbol };
}

// Now you can call it like a method ON Stock:
stock.ToStockDto();
// Instead of:
StockMappers.ToStockDto(stock);
```

**Rules:** must be in a `static class`, must be a `static method`, first param has `this`.

---

## 14. Generics

Type-safe code for ANY type. Same concept as TypeScript generics.

```csharp
List<int> numbers;             // T = int
List<Stock> stocks;            // T = Stock
Task<Stock?> result;           // async op returning nullable Stock
DbSet<Stock> table;            // queryable table of Stock entities

// Writing your own:
// TS:  function identity<T>(value: T): T { return value; }
// C#:
public T Identity<T>(T value) { return value; }
```

---

## 15. Lambda Expressions

C# lambdas = JS arrow functions.

```csharp
// JS:   (x) => x * 2
// C#:   x => x * 2

// Used with LINQ:
stocks.Select(s => s.Symbol)              // .map(s => s.symbol)
stocks.Where(s => s.Price > 100)          // .filter(s => s.price > 100)
stocks.FirstOrDefault(s => s.Id == 5)     // .find(s => s.id === 5)

// Expression-bodied members (short methods/properties):
public int TempF => 32 + (int)(TempC / 0.5556);
```

---

## 16. LINQ — The Superpower

LINQ (Language Integrated Query) = `.map()` + `.filter()` + `.reduce()` + SQL, all in one.

### JS ↔ LINQ

| JS | LINQ | Example |
|---|---|---|
| `.map()` | `.Select()` | `stocks.Select(s => s.Symbol)` |
| `.filter()` | `.Where()` | `stocks.Where(s => s.Price > 100)` |
| `.find()` | `.FirstOrDefault()` | `stocks.FirstOrDefault(s => s.Id == 5)` |
| `.some()` | `.Any()` | `stocks.Any(s => s.Price > 100)` |
| `.every()` | `.All()` | `stocks.All(s => s.Price > 0)` |
| `.sort()` | `.OrderBy()` | `stocks.OrderBy(s => s.Symbol)` |
| `.includes()` | `.Contains()` | `names.Contains("Alice")` |
| `.length` | `.Count()` | `stocks.Count()` |
| `.slice(0, 10)` | `.Take(10)` | `stocks.Take(10)` |
| `.slice(5)` | `.Skip(5)` | `stocks.Skip(5)` |

### Chaining

```csharp
var result = stocks
    .Where(s => s.Price > 100)        // filter
    .OrderBy(s => s.Symbol)           // sort
    .Select(s => s.Symbol)            // map
    .Take(10)                         // first 10
    .ToList();                        // execute
```

### With EF Core (translates to SQL)

```csharp
// C#:
await _context.Stocks
    .Where(s => s.Symbol.Contains("AAPL"))
    .OrderBy(s => s.CompanyName)
    .Skip(20).Take(10)
    .ToListAsync();

// Becomes SQL:
// SELECT * FROM Stocks WHERE Symbol LIKE '%AAPL%'
// ORDER BY CompanyName OFFSET 20 ROWS FETCH NEXT 10 ROWS ONLY
```

**Key insight:** `.ToListAsync()` is when the query actually hits the database. Everything before it just builds the query in memory (deferred execution).

---

## 17. Async/Await and Tasks

Works almost identically to JS.

| JS | C# |
|---|---|
| `Promise<T>` | `Task<T>` |
| `Promise<void>` | `Task` |
| `async function` | `async Task<T> MethodName()` |
| `await` | `await` |

```csharp
public async Task<Stock?> GetByIdAsync(int id)
{
    var stock = await _context.Stocks.FirstOrDefaultAsync(i => i.Id == id);
    return stock;
}
```

**Key differences from JS:**
1. Return type must be declared: `Task<Stock>`, not just `async`
2. Convention: async methods end with `Async` suffix
3. No `.then()/.catch()`: always use `await`

---

## 18. Namespaces

Organize code — like folders for types.

```csharp
namespace api.Models { public class Stock { } }   // define
using api.Models;                                  // import
```

Convention: namespaces match folder structure — `api/Models/Stock.cs` → `namespace api.Models`

---

## 19. Attributes (Decorators)

Attributes add metadata to code. C#'s version of decorators.

```csharp
[Route("api/stock")]                        // routing
[ApiController]                              // enables auto-validation
[HttpGet("{id:int}")]                        // HTTP verb + route
[Authorize]                                  // requires auth
[Required]                                   // validation
[MaxLength(10)]                              // validation
[Table("Stocks")]                            // EF Core table name
[Column(TypeName = "decimal(18,2)")]         // SQL column type
```

---

## 20. Records

Immutable data containers — perfect for DTOs. C# 9+.

```csharp
// Class (mutable):
public class StockDto { public int Id { get; set; } }

// Record (immutable, value equality built in):
public record StockDto(int Id, string Symbol);

var a = new StockDto(1, "AAPL");
var b = new StockDto(1, "AAPL");
a == b   // true! (classes would return false)
```

---

## 21. Pattern Matching

```csharp
// Type check + cast in one step
if (result is Stock stock) { Console.WriteLine(stock.Symbol); }

// Switch expressions
string msg = statusCode switch
{
    200 => "OK",
    404 => "Not Found",
    _ => "Unknown"        // _ = default
};
```

---

## 22. Common Gotchas

| Gotcha | Details |
|---|---|
| `==` on classes | Compares reference, not value. Use `.Equals()` or records. |
| No truthy/falsy | `if ("hello")` won't compile. Must be `bool`. Use `!string.IsNullOrEmpty()`. |
| No `===` | C# only has `==`. Behavior depends on type. |
| String comparison | Use `.Equals(..., StringComparison.OrdinalIgnoreCase)` not `.ToLower() ==` |
| `var` ≠ JS `var` | C# `var` is type-inferred at compile time. Type is locked forever. |
| `foreach` vs `for` | Use `foreach` unless you need the index. |

---

## 23. Quick Reference Card

| C# | JS/TS Equivalent |
|---|---|
| `var x = 10;` | `let x = 10;` |
| `$"Hello {name}"` | `` `Hello ${name}` `` |
| `x?.Property` | `x?.property` |
| `x ?? "default"` | `x ?? "default"` |
| `x => x * 2` | `x => x * 2` |
| `async Task<T>` | `async function(): Promise<T>` |
| `.Select()` | `.map()` |
| `.Where()` | `.filter()` |
| `.FirstOrDefault()` | `.find()` |
| `.Any()` | `.some()` |
| `.OrderBy()` | `.sort()` |
| `[Attribute]` | `@decorator` |
| `interface IFoo` | `interface Foo` |
| `List<T>` | `Array<T>` |
| `Dictionary<K,V>` | `Map<K,V>` |
