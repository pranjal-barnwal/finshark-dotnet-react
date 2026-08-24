using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace api.Data
{
    // The DbContext is the bridge between your C# models and the database.
    // IdentityDbContext<AppUser> adds all ASP.NET Identity tables (Users, Roles, Claims, etc.)
    // Node equivalent: combining your mongoose.connection + all model registrations in one place.
    public class ApplicationDBContext : IdentityDbContext<AppUser>
    {
        // DbContextOptions carries the connection string and provider config from Program.cs
        public ApplicationDBContext(DbContextOptions dbContextOptions)
        : base(dbContextOptions)
        {

        }

        // DbSet<T> = a queryable table. Each DbSet maps to one SQL table.
        // You query these like: _context.Stocks.Where(...).ToListAsync()
        public DbSet<Stock> Stocks { get; set; }
        public DbSet<Comment> Comments { get; set; }
        public DbSet<Portfolio> Portfolios { get; set; }

        // OnModelCreating: Fluent API for configuring relationships and seeding data.
        // Node equivalent: Sequelize associations (belongsTo, hasMany) + seeders.
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Composite primary key: (AppUserId, StockId) together form the PK.
            // This prevents duplicate entries (same user + same stock).
            builder.Entity<Portfolio>(x => x.HasKey(p => new { p.AppUserId, p.StockId }));

            // Configure one-to-many: one AppUser has many Portfolios
            builder.Entity<Portfolio>()
                .HasOne(u => u.AppUser)
                .WithMany(u => u.Portfolios)
                .HasForeignKey(p => p.AppUserId);

            // Configure one-to-many: one Stock has many Portfolios
            builder.Entity<Portfolio>()
                .HasOne(u => u.Stock)
                .WithMany(u => u.Portfolios)
                .HasForeignKey(p => p.StockId);

            // Seed data: inserts these roles when the migration runs.
            // Node equivalent: a seed file that runs INSERT statements.
            List<IdentityRole> roles = new List<IdentityRole>
            {
                new IdentityRole
                {
                    Name = "Admin",
                    NormalizedName = "ADMIN"
                },
                new IdentityRole
                {
                    Name = "User",
                    NormalizedName = "USER"
                },
            };
            builder.Entity<IdentityRole>().HasData(roles);
        }
    }
}