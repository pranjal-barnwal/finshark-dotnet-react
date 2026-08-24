using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using api.Data;
using api.Dtos.Stock;
using api.Helpers;
using api.Interfaces;
using api.Models;
using Microsoft.EntityFrameworkCore;

namespace api.Repository
{
    // Repository pattern: abstracts all database access for Stocks.
    // Controllers never touch EF Core directly — they go through this layer.
    // Node equivalent: a service/DAO file that wraps all Mongoose/Sequelize queries.
    public class StockRepository : IStockRepository
    {
        // ApplicationDBContext is the EF Core "connection" — like a Mongoose connection + models.
        // Injected via constructor DI.
        private readonly ApplicationDBContext _context;
        public StockRepository(ApplicationDBContext context)
        {
            _context = context;
        }

        public async Task<Stock> CreateAsync(Stock stockModel)
        {
            // AddAsync stages the insert (doesn't hit DB yet)
            await _context.Stocks.AddAsync(stockModel);
            // SaveChangesAsync flushes ALL pending changes to DB in one transaction.
            // Node/Mongoose equivalent: await stock.save()
            await _context.SaveChangesAsync();
            return stockModel;
        }

        public async Task<Stock?> DeleteAsync(int id)
        {
            var stockModel = await _context.Stocks.FirstOrDefaultAsync(x => x.Id == id);

            if (stockModel == null)
            {
                return null;
            }

            // Remove stages the delete — SaveChangesAsync actually executes the SQL DELETE
            _context.Stocks.Remove(stockModel);
            await _context.SaveChangesAsync();
            return stockModel;
        }

        // Builds a dynamic query with filtering, sorting, and pagination.
        // Node equivalent: building a Mongoose query chain: Model.find().sort().skip().limit()
        public async Task<List<Stock>> GetAllAsync(QueryObject query)
        {
            // .Include() = Mongoose .populate() — eagerly loads related Comments
            // .ThenInclude() = nested populate — loads AppUser inside each Comment
            // .AsQueryable() starts building the SQL query WITHOUT executing it yet
            var stocks = _context.Stocks.Include(c => c.Comments).ThenInclude(a => a.AppUser).AsQueryable();

            // Dynamically chain .Where() filters (only if values are provided)
            if (!string.IsNullOrWhiteSpace(query.CompanyName))
            {
                stocks = stocks.Where(s => s.CompanyName.Contains(query.CompanyName));
            }

            if (!string.IsNullOrWhiteSpace(query.Symbol))
            {
                stocks = stocks.Where(s => s.Symbol.Contains(query.Symbol));
            }

            // Dynamic sorting
            if (!string.IsNullOrWhiteSpace(query.SortBy))
            {
                if (query.SortBy.Equals("Symbol", StringComparison.OrdinalIgnoreCase))
                {
                    stocks = query.IsDecsending ? stocks.OrderByDescending(s => s.Symbol) : stocks.OrderBy(s => s.Symbol);
                }
            }

            // Pagination: Skip + Take = SQL OFFSET + LIMIT
            // Node equivalent: .skip((page-1) * size).limit(size)
            var skipNumber = (query.PageNumber - 1) * query.PageSize;


            // .ToListAsync() actually executes the built-up SQL query
            return await stocks.Skip(skipNumber).Take(query.PageSize).ToListAsync();
        }

        public async Task<Stock?> GetByIdAsync(int id)
        {
            return await _context.Stocks.Include(c => c.Comments).FirstOrDefaultAsync(i => i.Id == id);
        }

        public async Task<Stock?> GetBySymbolAsync(string symbol)
        {
            return await _context.Stocks.FirstOrDefaultAsync(s => s.Symbol == symbol);
        }

        public Task<bool> StockExists(int id)
        {
            return _context.Stocks.AnyAsync(s => s.Id == id);
        }

        // EF Core change tracking: when you modify properties of a tracked entity
        // and call SaveChangesAsync(), EF auto-generates an UPDATE SQL statement.
        // No need to call an explicit .update() — just mutate and save.
        public async Task<Stock?> UpdateAsync(int id, UpdateStockRequestDto stockDto)
        {
            var existingStock = await _context.Stocks.FirstOrDefaultAsync(x => x.Id == id);

            if (existingStock == null)
            {
                return null;
            }

            // These assignments are tracked by EF Core — it knows what changed
            existingStock.Symbol = stockDto.Symbol;
            existingStock.CompanyName = stockDto.CompanyName;
            existingStock.Purchase = stockDto.Purchase;
            existingStock.LastDiv = stockDto.LastDiv;
            existingStock.Industry = stockDto.Industry;
            existingStock.MarketCap = stockDto.MarketCap;

            await _context.SaveChangesAsync();

            return existingStock;
        }
    }
}