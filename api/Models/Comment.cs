using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace api.Models
{
    [Table("Comments")]
    public class Comment
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedOn { get; set; } = DateTime.Now;

        // Foreign key to Stock. The "?" makes it nullable (comment can exist without a stock).
        // EF Core auto-detects this as a FK because it matches the pattern: {NavProperty}Id
        public int? StockId { get; set; }
        // Navigation property: loads the related Stock object when using .Include()
        public Stock? Stock { get; set; }

        // Foreign key + navigation to the user who wrote this comment
        public string AppUserId { get; set; }
        public AppUser AppUser { get; set; }
    }
}