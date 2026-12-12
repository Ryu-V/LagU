using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LagU.Data;

namespace LagU.Controllers
{
    public class StallsController : Controller
    {
        private readonly AppDbContext _context;

        public StallsController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> OpenToday()
        {
            var openStalls = await _context.Stalls
                .Include(s => s.Seller)
                .Include(s => s.Items)
                .Where(s => s.IsOpen)
                .ToListAsync();

            return View(openStalls);
        }
    }
}