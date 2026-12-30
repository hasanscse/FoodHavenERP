using FoodHavenERP.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodHavenERP.Controllers
{
    public class HomeController(AppDbContext db) : Controller
    {
        public async Task<IActionResult> Index()
        {
            return View(
                await db.Foods
                    .Where(x => x.IsAvailable)
                    .OrderBy(x => x.Name)
                    .ToListAsync()
            );
        }

        public IActionResult Error()
        {
            return View();
        }
    }
}