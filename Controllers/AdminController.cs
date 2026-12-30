using FoodHavenERP.Data;
using FoodHavenERP.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodHavenERP.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController(AppDbContext db) : Controller
    {
        public async Task<IActionResult> Index()
        {
            var paid = await db.Orders
                .Where(x => x.IsPaid)
                .ToListAsync();

            var costs = await db.Lines
                .Where(x => x.Order.IsPaid)
                .SumAsync(x => (decimal?)(x.Quantity * x.UnitMakingCost)) ?? 0m;

            var expenses = await db.JournalLines
                .Where(x => x.Account.Code == "5000")
                .SumAsync(x => (decimal?)(x.Debit - x.Credit)) ?? 0m;

            ViewData["Sales"] = paid.Sum(x => x.Subtotal - x.DiscountAmount);
            ViewData["Costs"] = costs;
            ViewData["Expenses"] = expenses;

            ViewData["Orders"] = await db.Orders.CountAsync();

            return View();
        }

        public async Task<IActionResult> Foods()
        {
            return View(
                await db.Foods
                    .OrderBy(x => x.Name)
                    .ToListAsync()
            );
        }

        [HttpGet]
        public async Task<IActionResult> EditFood(int? id)
        {
            return View(
                id.HasValue
                    ? await db.Foods.FindAsync(id.Value) ?? new FoodItem()
                    : new FoodItem()
            );
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditFood(FoodItem input)
        {
            if (
                string.IsNullOrWhiteSpace(input.Name) ||
                input.Name.Length > 150 ||
                string.IsNullOrWhiteSpace(input.Category) ||
                input.Category.Length > 60 ||
                input.Price < 0 ||
                input.Price > 1000000 ||
                input.MakingCost < 0 ||
                input.MakingCost > 1000000 ||
                (input.ImageUrl?.Length ?? 0) > 500
            )
            {
                ModelState.AddModelError(
                    "",
                    "Enter valid food details and prices."
                );

                return View(input);
            }

            if (input.Id == 0)
            {
                db.Foods.Add(new FoodItem
                {
                    Name = input.Name.Trim(),
                    Category = input.Category.Trim(),
                    MakingCost = input.MakingCost,
                    Price = input.Price,
                    ImageUrl = input.ImageUrl ?? "",
                    IsAvailable = input.IsAvailable
                });
            }
            else
            {
                var food = await db.Foods.FindAsync(input.Id);

                if (food == null)
                {
                    return NotFound();
                }

                food.Name = input.Name.Trim();
                food.Category = input.Category.Trim();
                food.MakingCost = input.MakingCost;
                food.Price = input.Price;
                food.ImageUrl = input.ImageUrl ?? "";
                food.IsAvailable = input.IsAvailable;
            }

            await db.SaveChangesAsync();

            return RedirectToAction(nameof(Foods));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleFood(int id)
        {
            var f = await db.Foods.FindAsync(id);

            if (f == null)
            {
                return NotFound();
            }

            f.IsAvailable = !f.IsAvailable;

            await db.SaveChangesAsync();

            return RedirectToAction(nameof(Foods));
        }

        public async Task<IActionResult> Orders()
        {
            return View(
                await db.Orders
                    .Include(x => x.Lines)
                    .ThenInclude(x => x.Food)
                    .OrderByDescending(x => x.Id)
                    .Take(200)
                    .ToListAsync()
            );
        }

        [HttpGet]
        public async Task<IActionResult> NewOrder()
        {
            ViewData["Foods"] = await db.Foods
                .Where(x => x.IsAvailable)
                .OrderBy(x => x.Name)
                .ToListAsync();

            return View(new OrderInput());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NewOrder(OrderInput input)
        {
            ViewData["Foods"] = await db.Foods
                .Where(x => x.IsAvailable)
                .OrderBy(x => x.Name)
                .ToListAsync();

            if (
                input.Items == null ||
                input.Items.Count < 1 ||
                input.Items.Count > 100
            )
            {
                ModelState.AddModelError("", "Add 1 to 100 items.");
                return View(input);
            }

            if (!ModelState.IsValid)
            {
                return View(input);
            }

            var grouped = input.Items
                .GroupBy(x => x.FoodId)
                .Select(g => new
                {
                    Id = g.Key,
                    Qty = g.Sum(x => x.Quantity)
                })
                .ToList();

            if (grouped.Any(x => x.Qty < 1 || x.Qty > 100))
            {
                ModelState.AddModelError(
                    "",
                    "Maximum 100 units per food."
                );

                return View(input);
            }

            var ids = grouped
                .Select(x => x.Id)
                .ToList();

            var foods = await db.Foods
                .Where(x => ids.Contains(x.Id) && x.IsAvailable)
                .ToDictionaryAsync(x => x.Id);

            if (foods.Count != grouped.Count)
            {
                ModelState.AddModelError(
                    "",
                    "One or more foods are unavailable."
                );

                return View(input);
            }

            var lines = grouped
                .Select(x => new OrderLine
                {
                    FoodId = x.Id,
                    Quantity = x.Qty,
                    UnitPrice = foods[x.Id].Price,
                    UnitMakingCost = foods[x.Id].MakingCost
                })
                .ToList();

            var subtotal = lines.Sum(
                x => x.UnitPrice * x.Quantity
            );

            if (input.DiscountAmount > subtotal)
            {
                ModelState.AddModelError(
                    "",
                    "Discount exceeds subtotal."
                );

                return View(input);
            }

            var vat = Math.Round(
                (subtotal - input.DiscountAmount) * input.VatRate / 100m,
                2,
                MidpointRounding.AwayFromZero
            );

            db.Orders.Add(new FoodOrder
            {
                CustomerName = input.CustomerName.Trim(),
                TableNumber = (input.TableNumber ?? "").Trim(),
                Lines = lines,
                Subtotal = subtotal,
                DiscountAmount = input.DiscountAmount,
                VatRate = input.VatRate,
                VatAmount = vat,
                Total = subtotal - input.DiscountAmount + vat
            });

            await db.SaveChangesAsync();

            return RedirectToAction(nameof(Orders));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Status(int id, string status)
        {
            if (!new[]
            {
                "Pending",
                "Preparing",
                "Ready",
                "Served",
                "Cancelled"
            }.Contains(status))
            {
                return BadRequest();
            }

            var o = await db.Orders.FindAsync(id);

            if (o == null)
            {
                return NotFound();
            }

            if (o.IsPaid)
            {
                return BadRequest("Paid orders are locked.");
            }

            o.Status = status;

            await db.SaveChangesAsync();

            return RedirectToAction(nameof(Orders));
        }

        [HttpGet]
        public async Task<IActionResult> Pay(int id)
        {
            var o = await db.Orders.FindAsync(id);

            if (o == null)
            {
                return NotFound();
            }

            if (o.IsPaid || o.Status != "Served")
            {
                return RedirectToAction(nameof(Orders));
            }

            ViewData["Order"] = o;

            return View(new PaymentInput
            {
                OrderId = id,
                AmountTendered = o.Total
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Pay(PaymentInput input)
        {
            var order = await db.Orders
                .Include(x => x.Lines)
                .FirstOrDefaultAsync(x => x.Id == input.OrderId);

            if (order == null)
            {
                return NotFound();
            }

            if (order.IsPaid || order.Status != "Served")
            {
                return BadRequest("Order is not payable.");
            }

            if (!new[] { "Cash", "Card", "Mobile" }.Contains(input.Method))
            {
                ModelState.AddModelError("", "Invalid method.");
            }

            if (
                input.Method != "Cash" &&
                string.IsNullOrWhiteSpace(input.Reference)
            )
            {
                ModelState.AddModelError(
                    "",
                    "Transaction reference is required."
                );
            }

            if (input.Method == "Cash" && input.AmountTendered < order.Total)
            {
                ModelState.AddModelError("", "Insufficient cash.");
            }

            if (input.Method != "Cash" && input.AmountTendered != order.Total)
            {
                ModelState.AddModelError(
                    "",
                    "Amount must equal total."
                );
            }

            if (!ModelState.IsValid)
            {
                ViewData["Order"] = order;
                return View(input);
            }

            await using var tx = await db.Database.BeginTransactionAsync();

            var change = input.Method == "Cash"
                ? input.AmountTendered - order.Total
                : 0m;

            var now = DateTime.UtcNow;

            var updated = await db.Orders
                .Where(x =>
                    x.Id == order.Id &&
                    !x.IsPaid &&
                    x.Status == "Served"
                )
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.IsPaid, true)
                    .SetProperty(x => x.PaymentMethod, input.Method)
                    .SetProperty(
                        x => x.PaymentReference,
                        input.Method == "Cash" ? "" : input.Reference.Trim()
                    )
                    .SetProperty(x => x.AmountTendered, input.AmountTendered)
                    .SetProperty(x => x.ChangeAmount, change)
                    .SetProperty(x => x.PaidAt, now)
                );

            if (updated == 0)
            {
                return Conflict("Already paid.");
            }

            var accounts = await db.Accounts
                .ToDictionaryAsync(x => x.Code, x => x.Id);

            var code = input.Method == "Cash"
                ? "1000"
                : input.Method == "Card"
                    ? "1010"
                    : "1020";

            var cost = order.Lines.Sum(
                x => x.Quantity * x.UnitMakingCost
            );

            var journal = new JournalEntry
            {
                OrderId = order.Id,
                Description = $"POS sale #{order.Id}",

                Lines = new()
                {
                    new JournalLine
                    {
                        AccountId = accounts[code],
                        Debit = order.Total
                    },

                    new JournalLine
                    {
                        AccountId = accounts["4000"],
                        Credit = order.Subtotal - order.DiscountAmount
                    }
                }
            };

            if (order.VatAmount > 0)
            {
                journal.Lines.Add(new JournalLine
                {
                    AccountId = accounts["2100"],
                    Credit = order.VatAmount
                });
            }

            if (cost > 0)
            {
                journal.Lines.Add(new JournalLine
                {
                    AccountId = accounts["5100"],
                    Debit = cost
                });

                journal.Lines.Add(new JournalLine
                {
                    AccountId = accounts["1200"],
                    Credit = cost
                });
            }

            db.Journals.Add(journal);

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return RedirectToAction(
                nameof(Bill),
                new { id = order.Id }
            );
        }

        public async Task<IActionResult> Bill(int id)
        {
            var o = await db.Orders
                .Include(x => x.Lines)
                .ThenInclude(x => x.Food)
                .FirstOrDefaultAsync(x => x.Id == id);

            return o == null
                ? NotFound()
                : View(o);
        }
    }
}