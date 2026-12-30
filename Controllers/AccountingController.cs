using FoodHavenERP.Data;
using FoodHavenERP.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodHavenERP.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AccountingController(AppDbContext db) : Controller
    {
        public async Task<IActionResult> Index()
        {
            ViewData["JournalCount"] = await db.Journals.CountAsync();

            ViewData["Debits"] = await db.JournalLines
                .SumAsync(x => (decimal?)x.Debit) ?? 0m;

            ViewData["Credits"] = await db.JournalLines
                .SumAsync(x => (decimal?)x.Credit) ?? 0m;

            return View();
        }

        public async Task<IActionResult> Accounts()
        {
            return View(
                await db.Accounts
                    .OrderBy(x => x.Code)
                    .ToListAsync()
            );
        }

        public async Task<IActionResult> Journals()
        {
            return View(
                await db.Journals
                    .Include(x => x.Lines)
                    .ThenInclude(x => x.Account)
                    .OrderByDescending(x => x.Id)
                    .Take(250)
                    .ToListAsync()
            );
        }

        public async Task<IActionResult> TrialBalance()
        {
            var accounts = await db.Accounts
                .OrderBy(x => x.Code)
                .ToListAsync();

            var sums = await db.JournalLines
                .GroupBy(x => x.AccountId)
                .Select(g => new
                {
                    Id = g.Key,
                    Debit = g.Sum(x => x.Debit),
                    Credit = g.Sum(x => x.Credit)
                })
                .ToListAsync();

            ViewData["Balances"] = sums.ToDictionary(
                x => x.Id,
                x => x.Debit - x.Credit
            );

            return View(accounts);
        }

        [HttpGet]
        public IActionResult Expense()
        {
            return View(new ExpenseInput());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Expense(ExpenseInput input)
        {
            if (!new[] { "1000", "1010", "1020" }.Contains(input.PaidFrom))
            {
                ModelState.AddModelError("", "Invalid account.");
            }

            if (!ModelState.IsValid)
            {
                return View(input);
            }

            var accounts = await db.Accounts
                .ToDictionaryAsync(x => x.Code, x => x.Id);

            db.Journals.Add(new JournalEntry
            {
                Description = "Expense: " + input.Description.Trim(),

                Lines = new()
                {
                    new JournalLine
                    {
                        AccountId = accounts["5000"],
                        Debit = input.Amount
                    },

                    new JournalLine
                    {
                        AccountId = accounts[input.PaidFrom],
                        Credit = input.Amount
                    }
                }
            });

            await db.SaveChangesAsync();

            return RedirectToAction(nameof(Journals));
        }

        public async Task<IActionResult> ProfitLoss(DateTime? from, DateTime? to)
        {
            var today = DateTime.UtcNow.Date;

            var start = (from ?? new DateTime(today.Year, today.Month, 1)).Date;
            var end = (to ?? today).Date;

            var report = new ProfitLossReport
            {
                From = start,
                To = end
            };

            if (start > end || end >= DateTime.MaxValue.Date)
            {
                ModelState.AddModelError("", "Invalid date range.");
                return View(report);
            }

            var endExclusive = end.AddDays(1);

            var data = await db.JournalLines
                .AsNoTracking()
                .Where(x =>
                    x.Journal.PostedAt >= start &&
                    x.Journal.PostedAt < endExclusive &&
                    (x.Account.Type == "Revenue" ||
                     x.Account.Type == "Expense"))
                .GroupBy(x => new
                {
                    x.Account.Code,
                    x.Account.Name,
                    x.Account.Type
                })
                .Select(g => new
                {
                    g.Key.Code,
                    g.Key.Name,
                    g.Key.Type,
                    Debit = g.Sum(x => x.Debit),
                    Credit = g.Sum(x => x.Credit)
                })
                .ToListAsync();

            report.Revenue = data
                .Where(x => x.Type == "Revenue")
                .Select(x => new ProfitLossRow
                {
                    Code = x.Code,
                    Name = x.Name,
                    Amount = x.Credit - x.Debit
                })
                .ToList();

            report.Expenses = data
                .Where(x => x.Type == "Expense")
                .Select(x => new ProfitLossRow
                {
                    Code = x.Code,
                    Name = x.Name,
                    Amount = x.Debit - x.Credit
                })
                .ToList();

            return View(report);
        }
    }
}