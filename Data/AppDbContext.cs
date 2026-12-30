using Microsoft.EntityFrameworkCore;

namespace FoodHavenERP.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options)
        : DbContext(options)
    {
        public DbSet<AdminUser> Admins => Set<AdminUser>();

        public DbSet<FoodItem> Foods => Set<FoodItem>();

        public DbSet<FoodOrder> Orders => Set<FoodOrder>();

        public DbSet<OrderLine> Lines => Set<OrderLine>();

        public DbSet<LedgerAccount> Accounts => Set<LedgerAccount>();

        public DbSet<JournalEntry> Journals => Set<JournalEntry>();

        public DbSet<JournalLine> JournalLines => Set<JournalLine>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            b.Entity<AdminUser>()
                .HasIndex(x => x.Username)
                .IsUnique();

            b.Entity<LedgerAccount>()
                .HasIndex(x => x.Code)
                .IsUnique();

            b.Entity<JournalEntry>()
                .HasIndex(x => x.OrderId)
                .IsUnique()
                .HasFilter("[OrderId] IS NOT NULL");

            foreach (var p in new[]
            {
                nameof(FoodItem.Price),
                nameof(FoodItem.MakingCost)
            })
            {
                b.Entity<FoodItem>()
                    .Property(p)
                    .HasPrecision(18, 2);
            }

            foreach (var p in new[]
            {
                nameof(OrderLine.UnitPrice),
                nameof(OrderLine.UnitMakingCost)
            })
            {
                b.Entity<OrderLine>()
                    .Property(p)
                    .HasPrecision(18, 2);
            }

            foreach (var p in new[]
            {
                nameof(FoodOrder.Subtotal),
                nameof(FoodOrder.DiscountAmount),
                nameof(FoodOrder.VatRate),
                nameof(FoodOrder.VatAmount),
                nameof(FoodOrder.Total),
                nameof(FoodOrder.AmountTendered),
                nameof(FoodOrder.ChangeAmount)
            })
            {
                b.Entity<FoodOrder>()
                    .Property(p)
                    .HasPrecision(18, 2);
            }

            b.Entity<JournalLine>()
                .Property(x => x.Debit)
                .HasPrecision(18, 2);

            b.Entity<JournalLine>()
                .Property(x => x.Credit)
                .HasPrecision(18, 2);

            b.Entity<OrderLine>()
                .HasOne(x => x.Order)
                .WithMany(x => x.Lines)
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            b.Entity<OrderLine>()
                .HasOne(x => x.Food)
                .WithMany()
                .HasForeignKey(x => x.FoodId)
                .OnDelete(DeleteBehavior.Restrict);

            b.Entity<JournalLine>()
                .HasOne(x => x.Journal)
                .WithMany(x => x.Lines)
                .HasForeignKey(x => x.JournalId)
                .OnDelete(DeleteBehavior.Cascade);

            b.Entity<JournalLine>()
                .HasOne(x => x.Account)
                .WithMany()
                .HasForeignKey(x => x.AccountId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    // Admin User Model
    public class AdminUser
    {
        public int Id { get; set; }

        public string Username { get; set; } = "";

        public string PasswordHash { get; set; } = "";
    }

    // Food Item Model
    public class FoodItem
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";

        public string Category { get; set; } = "Main";

        public decimal MakingCost { get; set; }

        public decimal Price { get; set; }

        public bool IsAvailable { get; set; } = true;

        public string ImageUrl { get; set; } = "";

        public decimal Profit => Price - MakingCost;

        public decimal Margin =>
            Price > 0
                ? Math.Round(Profit / Price * 100, 2)
                : 0;
    }

    // Food Order Model
    public class FoodOrder
    {
        public int Id { get; set; }

        public string CustomerName { get; set; } = "Walk-in";

        public string TableNumber { get; set; } = "";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string Status { get; set; } = "Pending";

        public bool IsPaid { get; set; }

        public decimal Subtotal { get; set; }

        public decimal DiscountAmount { get; set; }

        public decimal VatRate { get; set; }

        public decimal VatAmount { get; set; }

        public decimal Total { get; set; }

        public string PaymentMethod { get; set; } = "";

        public string PaymentReference { get; set; } = "";

        public decimal AmountTendered { get; set; }

        public decimal ChangeAmount { get; set; }

        public DateTime? PaidAt { get; set; }

        public List<OrderLine> Lines { get; set; } = new();
    }

    // Order Line Model
    public class OrderLine
    {
        public int Id { get; set; }

        public int OrderId { get; set; }

        public FoodOrder Order { get; set; } = null!;

        public int FoodId { get; set; }

        public FoodItem Food { get; set; } = null!;

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal UnitMakingCost { get; set; }
    }

    // Ledger Account Model
    public class LedgerAccount
    {
        public int Id { get; set; }

        public string Code { get; set; } = "";

        public string Name { get; set; } = "";

        public string Type { get; set; } = "";
    }

    // Journal Entry Model
    public class JournalEntry
    {
        public int Id { get; set; }

        public DateTime PostedAt { get; set; } = DateTime.UtcNow;

        public string Description { get; set; } = "";

        public int? OrderId { get; set; }

        public List<JournalLine> Lines { get; set; } = new();
    }

    // Journal Line Model
    public class JournalLine
    {
        public int Id { get; set; }

        public int JournalId { get; set; }

        public JournalEntry Journal { get; set; } = null!;

        public int AccountId { get; set; }

        public LedgerAccount Account { get; set; } = null!;

        public decimal Debit { get; set; }

        public decimal Credit { get; set; }
    }
}