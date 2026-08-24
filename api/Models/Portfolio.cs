using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace api.Models
{
    // Join table for many-to-many: User ↔ Stock.
    // A user can have many stocks in their portfolio, and a stock can be in many users' portfolios.
    // The composite primary key (AppUserId + StockId) is configured in ApplicationDBContext.
    [Table("Portfolios")]
    public class Portfolio
    {
        public string AppUserId { get; set; }
        public int StockId { get; set; }
        // Navigation properties to load the related User and Stock
        public AppUser AppUser { get; set; }
        public Stock Stock { get; set; }
    }
}