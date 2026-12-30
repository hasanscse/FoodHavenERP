using System.ComponentModel.DataAnnotations;

namespace FoodHavenERP.Models
{
    public class OrderInput
    {
        [Required]
        [StringLength(100)]
        public string CustomerName { get; set; } = "Walk-in";

        [StringLength(30)]
        public string TableNumber { get; set; } = "";

        [Range(0, 100000000)]
        public decimal DiscountAmount { get; set; }

        [Range(0, 100)]
        public decimal VatRate { get; set; }

        [Required]
        [MinLength(1)]
        public List<OrderItemInput> Items { get; set; } = new();
    }

    public class OrderItemInput
    {
        [Range(1, int.MaxValue)]
        public int FoodId { get; set; }

        [Range(1, 100)]
        public int Quantity { get; set; } = 1;
    }

    public class PaymentInput
    {
        public int OrderId { get; set; }

        [Required]
        public string Method { get; set; } = "Cash";

        [StringLength(100)]
        public string Reference { get; set; } = "";

        [Range(0, 100000000)]
        public decimal AmountTendered { get; set; }
    }

    public class ExpenseInput
    {
        [Required]
        [StringLength(200)]
        public string Description { get; set; } = "";

        [Range(0.01, 100000000)]
        public decimal Amount { get; set; }

        public string PaidFrom { get; set; } = "1000";
    }

    public class ProfitLossReport
    {
        public DateTime From { get; set; }

        public DateTime To { get; set; }

        public List<ProfitLossRow> Revenue { get; set; } = new();

        public List<ProfitLossRow> Expenses { get; set; } = new();

        public decimal TotalRevenue => Revenue.Sum(x => x.Amount);

        public decimal TotalExpenses => Expenses.Sum(x => x.Amount);

        public decimal NetProfit => TotalRevenue - TotalExpenses;
    }

    public class ProfitLossRow
    {
        public string Code { get; set; } = "";

        public string Name { get; set; } = "";

        public decimal Amount { get; set; }
    }
}