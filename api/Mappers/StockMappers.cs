using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using api.Dtos.Stock;
using api.Models;

namespace api.Mappers
{
    // Static class with extension methods for converting between Stock models and DTOs.
    // Extension methods let you call: stock.ToStockDto() instead of StockMappers.ToStockDto(stock)
    // Node equivalent: utility functions like toStockDto(stock) or .map() transforms.
    public static class StockMappers
    {
        // Model → DTO (for API responses — hides internal fields, reshapes data)
        public static StockDto ToStockDto(this Stock stockModel)
        {
            return new StockDto
            {
                Id = stockModel.Id,
                Symbol = stockModel.Symbol,
                CompanyName = stockModel.CompanyName,
                Purchase = stockModel.Purchase,
                LastDiv = stockModel.LastDiv,
                Industry = stockModel.Industry,
                MarketCap = stockModel.MarketCap,
                // Recursively map nested Comments to CommentDtos
                Comments = stockModel.Comments.Select(c => c.ToCommentDto()).ToList()
            };
        }

        // DTO → Model (for creating a new stock from user input)
        // Note: Id is NOT set here — EF Core auto-generates it on insert
        public static Stock ToStockFromCreateDTO(this CreateStockRequestDto stockDto)
        {
            return new Stock
            {
                Symbol = stockDto.Symbol,
                CompanyName = stockDto.CompanyName,
                Purchase = stockDto.Purchase,
                LastDiv = stockDto.LastDiv,
                Industry = stockDto.Industry,
                MarketCap = stockDto.MarketCap
            };
        }

        // External API response → internal Model (maps FMP API fields to our Stock fields)
        public static Stock ToStockFromFMP(this FMPStock fmpStock)
        {
            return new Stock
            {
                Symbol = fmpStock.symbol,
                CompanyName = fmpStock.companyName,
                Purchase = (decimal)fmpStock.price,
                LastDiv = (decimal)fmpStock.lastDiv,
                Industry = fmpStock.industry,
                MarketCap = fmpStock.mktCap
            };
        }
    }
}