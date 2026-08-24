using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace api.Models
{
    // [Table] maps this class to the "Stocks" table in SQL Server.
    // Node equivalent: mongoose.model('Stock', schema, 'stocks')
    [Table("Stocks")]
    public class Stock
    {
        // EF Core convention: property named "Id" becomes the auto-increment primary key.
        // No [Key] annotation needed — EF infers it from the name.
        public int Id { get; set; }
        public string Symbol { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;

        // [Column(TypeName)] controls the exact SQL column type.
        // decimal(18,2) = 18 total digits, 2 decimal places. Important for financial data.
        [Column(TypeName = "decimal(18,2)")]
        public decimal Purchase { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal LastDiv { get; set; }
        public string Industry { get; set; } = string.Empty;
        public long MarketCap { get; set; }

        // Navigation properties: define relationships between tables.
        // One Stock has many Comments. EF Core uses these for .Include() (eager loading).
        // Node/Mongoose equivalent: using .populate('comments') after defining a ref.
        public List<Comment> Comments { get; set; } = new List<Comment>();
        // Many-to-many with AppUser through the Portfolio join table
        public List<Portfolio> Portfolios { get; set; } = new List<Portfolio>();

    }
}