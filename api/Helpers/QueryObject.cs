using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace api.Helpers
{
    // POCO (Plain Old C# Object) used to capture query string parameters.
    // When used with [FromQuery] in a controller, ASP.NET auto-binds:
    //   GET /api/stock?Symbol=AAPL&PageSize=10 → QueryObject { Symbol = "AAPL", PageSize = 10 }
    // Defaults ensure the API works even without any query params.
    public class QueryObject
    {
        public string? Symbol { get; set; } = null;
        public string? CompanyName { get; set; } = null;
        public string? SortBy { get; set; } = null;
        public bool IsDecsending { get; set; } = false;
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}