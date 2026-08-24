using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using api.Dtos.Stock;
using api.Helpers;
using api.Models;

namespace api.Interfaces
{
    // Interface = a contract that defines WHAT methods must exist, but not HOW.
    // StockRepository implements this interface with actual EF Core queries.
    // Controllers depend on this interface (not the concrete class) — enables DI and testing.
    // Node equivalent: TypeScript interface, but enforced at compile time and used for DI.
    public interface IStockRepository
    {
        // Task<T> = Promise<T> in Node. All DB operations are async.
        Task<List<Stock>> GetAllAsync(QueryObject query);
        // "?" after Stock means the return can be null (stock not found)
        Task<Stock?> GetByIdAsync(int id);
        Task<Stock?> GetBySymbolAsync(string symbol);
        Task<Stock> CreateAsync(Stock stockModel);
        Task<Stock?> UpdateAsync(int id, UpdateStockRequestDto stockDto);
        Task<Stock?> DeleteAsync(int id);
        Task<bool> StockExists(int id);
    }
}