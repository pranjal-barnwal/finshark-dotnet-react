# FinShark - Stock Portfolio Tracker

A full-stack stock portfolio application built with **ASP.NET Core 8** and **React (TypeScript)**. Users can register/login, browse stocks, leave comments, and manage a personal stock watchlist. Stock data is fetched from the [Financial Modeling Prep API](https://financialmodelingprep.com/).

![Finshark landing page](./homepage.png)


## Tech Stack

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core 8, Entity Framework Core, ASP.NET Identity |
| Frontend | React 18, TypeScript, Tailwind CSS, Axios |
| Database | SQL Server (Azure SQL) |
| Auth | JWT Bearer tokens |
| External API | Financial Modeling Prep (stock data) |

## Project Structure

```
api/                    # ASP.NET Core Web API
├── Controllers/        # Route handlers (Stock, Comment, Portfolio, Account)
├── Models/             # EF Core entities (Stock, Comment, Portfolio, AppUser)
├── Dtos/               # Request/response data shapes
├── Mappers/            # Model ↔ DTO converters (extension methods)
├── Repository/         # Data access layer (Repository pattern)
├── Service/            # Business logic (JWT tokens, external API calls)
├── Interfaces/         # Contracts for DI
├── Data/               # DbContext (EF Core database config)
├── Migrations/         # EF Core database migrations
├── Helpers/            # Query objects for filtering/sorting/pagination
└── Extensions/         # Utility extension methods

frontend/               # React TypeScript app
├── src/
│   ├── Services/       # API calls to the backend
│   ├── Context/        # Auth context (JWT state management)
│   ├── Components/     # Reusable UI components
│   ├── Pages/          # Route pages
│   └── api.tsx         # Direct calls to FMP external API

zerodha/                # Separate .NET project (starter template)
```

## API Endpoints

### Account
- `POST /api/account/register` — Create user account
- `POST /api/account/login` — Authenticate and get JWT token

### Stocks
- `GET /api/stock` — List stocks (filterable, sortable, paginated) `[Auth]`
- `GET /api/stock/{id}` — Get stock by ID
- `POST /api/stock` — Create a stock
- `PUT /api/stock/{id}` — Update a stock
- `DELETE /api/stock/{id}` — Delete a stock

### Comments
- `GET /api/comment` — List comments (filter by stock symbol) `[Auth]`
- `GET /api/comment/{id}` — Get comment by ID
- `POST /api/comment/{symbol}` — Create comment on a stock
- `PUT /api/comment/{id}` — Update a comment
- `DELETE /api/comment/{id}` — Delete a comment

### Portfolio
- `GET /api/portfolio` — Get user's portfolio `[Auth]`
- `POST /api/portfolio?symbol=AAPL` — Add stock to portfolio `[Auth]`
- `DELETE /api/portfolio?symbol=AAPL` — Remove stock from portfolio `[Auth]`

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 18+](https://nodejs.org/)
- SQL Server (local or Azure SQL)
- [Financial Modeling Prep API key](https://financialmodelingprep.com/developer)

## Getting Started

### 1. Configure the database

Update the connection string in `api/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=your-server;Database=finshark;User Id=your-user;Password=your-password;..."
  }
}
```

### 2. Run database migrations

```bash
cd api
dotnet ef database update
```

### 3. Start the backend

```bash
cd api
dotnet watch run
```

The API runs at `http://localhost:5167` with Swagger UI at `/swagger`.

### 4. Start the frontend

```bash
cd frontend
npm install
npm start
```

The React app runs at `http://localhost:3000`.

## Configuration

Key settings in `api/appsettings.json`:

| Key | Purpose |
|---|---|
| `ConnectionStrings:DefaultConnection` | SQL Server connection string |
| `FMPKey` | Financial Modeling Prep API key |
| `JWT:Issuer` | JWT token issuer |
| `JWT:Audience` | JWT token audience |
| `JWT:SigningKey` | Secret key for signing JWT tokens |

## Notes

- The codebase is heavily commented with Node.js/Express equivalents for developers transitioning from JavaScript — see [NOTES.md](NOTES.md) for a full learning guide.
- Password requirements: 12+ characters, uppercase, lowercase, digit, and special character.
- The frontend hardcodes the backend URL as `http://localhost:5167/api/` in the service files.
