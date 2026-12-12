using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LagU.Data;
using LagU.Models;

namespace LagU.Controllers
{
    [Authorize]
    public class SellersController : Controller
    {
        private readonly AppDbContext _context;

        public SellersController(AppDbContext context)
        {
            _context = context;
        }

        private async Task<Stall?> GetCurrentSellerStallAsync()
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idClaim, out int sellerId))
                return null;

            return await _context.Stalls
                .Include(s => s.Seller)
                .Include(s => s.Items)
                .Include(s => s.Links)
                .FirstOrDefaultAsync(s => s.SellerId == sellerId);
        }
        //===================================================================================OVERVIEW
        [HttpGet]
        public async Task<IActionResult> Start()
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idClaim, out int sellerId))
                return RedirectToAction("Login", "Account");

            var stall = await GetCurrentSellerStallAsync();

            // If the seller is logged in but hasn't finished setting up a stall yet,
            // load their Seller profile into an empty Stall instead of bouncing to Login
            if (stall == null)
            {
                var seller = await _context.Sellers.FindAsync(sellerId);
                if (seller == null)
                    return RedirectToAction("Login", "Account");

                stall = new Stall
                {
                    SellerId = seller.Id,
                    Seller = seller
                };
            }
            //Add a update functionality to it so it depednds on how many message and notifs are
            var vm = new SellerDashboardViewModel
            {
                Stall = stall,
                NotificationCount = 0,
                CommentsBadge = stall.UnansweredComments,
                MessagesBadge = 0
            };

            return View(vm);
        }
        //===================================================================================DAILY POST
        [HttpGet]
        public async Task<IActionResult> DailyPost()
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idClaim, out int sellerId))
                return RedirectToAction("Login", "Account");

            var stall = await GetCurrentSellerStallAsync();

            // If the logged-in seller doesn't have a stall record yet, initialize one instead of looping
            if (stall == null)
            {
                var seller = await _context.Sellers.FindAsync(sellerId);
                if (seller == null)
                    return RedirectToAction("Login", "Account");

                stall = new Stall
                {
                    SellerId = seller.Id,
                    Seller = seller
                };
            }

            var vm = new SellerDashboardViewModel
            {
                Stall = stall,
                NotificationCount = 3,
                CommentsBadge = stall.UnansweredComments,
                MessagesBadge = 2
            };

            return View(vm);
        }
        //===================================================================================POSTING
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PublishDailyPost(
            string campusLocation,
            TimeOnly? opensAt,
            TimeOnly? closesAt,
            string? dailyMessage)
        {
            var stall = await GetCurrentSellerStallAsync();
            if (stall == null)
                return RedirectToAction("Login", "Account");

            var parts = (campusLocation ?? "").Split(',', 2, StringSplitOptions.TrimEntries);
            stall.SpotName = parts.Length > 0 ? parts[0] : "";
            stall.LocationNote = parts.Length > 1 ? parts[1] : null;

            stall.OpensAt = opensAt;
            stall.ClosesAt = closesAt;
            stall.DailyMessage = dailyMessage;
            stall.IsOpen = true;
            stall.PostedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            return RedirectToAction("OpenToday", "Stalls");
        }
        //===================================================================================UPDATE_STATUS
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleOpen()
        {
            var stall = await GetCurrentSellerStallAsync();
            if (stall == null) return Unauthorized();

            stall.IsOpen = !stall.IsOpen;
            await _context.SaveChangesAsync();

            return Json(new { isOpen = stall.IsOpen });
        }
        //===================================================================================UPDATE_ITEM
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateItemStatus(int itemId, ItemStatus status)
        {
            var stall = await GetCurrentSellerStallAsync();
            if (stall == null) return Unauthorized();

            var item = stall.Items.FirstOrDefault(i => i.Id == itemId);
            if (item == null) return NotFound();

            item.Status = status;
            await _context.SaveChangesAsync();

            int availableCount = stall.Items.Count(i => i.Status == ItemStatus.Available);
            int totalCount = stall.Items.Count;

            return Json(new { availableCount, totalCount });
        }
        //===================================================================================SAVE_ITEM
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveItem(int id, string name, decimal price)
        {
            var stall = await GetCurrentSellerStallAsync();
            if (stall == null) return RedirectToAction("Login", "Account");

            if (id == 0)
            {
                stall.Items.Add(new StallItem
                {
                    Name = name.Trim(),
                    Price = Convert.ToInt32(price),//manual conversion impementation by ram
                    Status = ItemStatus.Available
                });
            }
            else
            {
                var existing = stall.Items.FirstOrDefault(i => i.Id == id);
                if (existing != null)
                {
                    existing.Name = name.Trim();
                    existing.Price = Convert.ToInt32(price);
                }
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("Start");
        }
        //===================================================================================DELETE_ITEM
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteItem(int id)
        {
            var stall = await GetCurrentSellerStallAsync();
            if (stall == null) return RedirectToAction("Login", "Account");

            var existing = stall.Items.FirstOrDefault(i => i.Id == id);
            if (existing != null)
            {
                _context.Remove(existing);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Start");
        }
        //===================================================================================UPDATE_LOCATION
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateLocation(string spotName, string? locationNote)
        {
            var stall = await GetCurrentSellerStallAsync();
            if (stall == null) return RedirectToAction("Login", "Account");

            stall.SpotName = spotName.Trim();
            stall.LocationNote = string.IsNullOrWhiteSpace(locationNote) ? null : locationNote.Trim();
            await _context.SaveChangesAsync();

            return RedirectToAction("Start");
        }
        //===================================================================================UPDATE_TIME
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateHours(TimeOnly opensAt, TimeOnly closesAt)
        {
            var stall = await GetCurrentSellerStallAsync();
            if (stall == null) return RedirectToAction("Login", "Account");

            stall.OpensAt = opensAt;
            stall.ClosesAt = closesAt;
            await _context.SaveChangesAsync();

            return RedirectToAction("Start");
        }
        //-----------------------------------------------------------------------------------Stall Management Page Controller--------------------------------------------------------------------------//
        [HttpGet]
        public async Task<IActionResult> MyStall()
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idClaim, out int sellerId))
                return RedirectToAction("Login", "Account");

            var stall = await GetCurrentSellerStallAsync();
            if (stall == null)
            {
                var seller = await _context.Sellers.FindAsync(sellerId);
                if (seller == null)
                    return RedirectToAction("Login", "Account");

                stall = new Stall { SellerId = seller.Id, Seller = seller };
            }

            var vm = new SellerDashboardViewModel
            {
                Stall = stall,
                NotificationCount = 3,
                CommentsBadge = stall.UnansweredComments,
                MessagesBadge = 2
            };

            return View(vm);
        }

        //================================================================================================================CREATES A NEW STALL
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveStallDetails(
            string name,
            string category,
            string? about,
            string? payments,
            string? socialUrl,
            IFormFile? coverFile)
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idClaim, out int sellerId))
                return RedirectToAction("Login", "Account");

            var stall = await GetCurrentSellerStallAsync();
            if (stall == null)
            {
                var seller = await _context.Sellers.FindAsync(sellerId);
                if (seller == null)
                    return RedirectToAction("Login", "Account");

                stall = new Stall
                {
                    SellerId = seller.Id,
                    Seller = seller,
                    IsOpen = false
                };
                _context.Stalls.Add(stall);
            }

            stall.Name = name.Trim();
            stall.Category = category;
            stall.DailyMessage = string.IsNullOrWhiteSpace(about) ? null : about.Trim();

            stall.Payments = string.IsNullOrWhiteSpace(payments)
                ? new List<string>()
                : payments.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

            stall.Links.Clear();
            if (!string.IsNullOrWhiteSpace(socialUrl))
            {
                stall.Links.Add(new StallLink { Label = "Social", Url = socialUrl.Trim() });
            }

            if (coverFile != null && coverFile.Length > 0)
            {
                var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "stalls");
                Directory.CreateDirectory(uploadsDir);

                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(coverFile.FileName)}";
                var filePath = Path.Combine(uploadsDir, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await coverFile.CopyToAsync(stream);
                }

                stall.CoverImage = $"/images/stalls/{fileName}";
            }

            await _context.SaveChangesAsync();
            TempData["SavedMessage"] = "Stall details saved!";

            return RedirectToAction("MyStall");
        }
        //================================================================================================================COMMENTS
        [HttpGet]
        public async Task<IActionResult> Comments()
        {
            var stall = await GetCurrentSellerStallAsync();
            if (stall == null) return RedirectToAction("Start", "Sellers");
            return View(new SellerDashboardViewModel { Stall = stall });
        }
        //================================================================================================================MESSAGE
        [HttpGet]
        public async Task<IActionResult> Messages()
        {
            var stall = await GetCurrentSellerStallAsync();
            if (stall == null) return RedirectToAction("Start", "Sellers");
            return View(new SellerDashboardViewModel { Stall = stall });
        }
    }
}