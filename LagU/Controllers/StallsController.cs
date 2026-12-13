using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LagU.Data;
using LagU.Models;

namespace LagU.Controllers
{
    public class StallsController : Controller
    {
        private readonly AppDbContext _context;

        public StallsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> OpenToday()
        {
            var openStalls = await _context.Stalls
                .Include(s => s.Seller)
                .Include(s => s.Items)
                .Where(s => s.IsOpen)
                .ToListAsync();

            var likedIds = new HashSet<int>();
            if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
            {
                likedIds = (await _context.StallLikes
                    .Where(l => l.UserId == userId)
                    .Select(l => l.StallId)
                    .ToListAsync())
                    .ToHashSet();
            }

            ViewBag.LikedStallIds = likedIds;
            return View(openStalls);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleLike(int stallId)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
            {
                return Unauthorized(new { loginUrl = Url.Action("Login", "Account") });
            }

            var stall = await _context.Stalls.FindAsync(stallId);
            if (stall == null) return NotFound();

            var existingLike = await _context.StallLikes
                .FirstOrDefaultAsync(l => l.StallId == stallId && l.UserId == userId);

            bool isLiked;
            if (existingLike != null)
            {
                _context.StallLikes.Remove(existingLike);
                stall.LikesToday = Math.Max(0, stall.LikesToday - 1);
                isLiked = false;
            }
            else
            {
                _context.StallLikes.Add(new StallLike
                {
                    StallId = stallId,
                    UserId = userId,
                    LikedAt = DateTime.Now
                });
                stall.LikesToday += 1;
                isLiked = true;
            }

            await _context.SaveChangesAsync();

            return Json(new { likesToday = stall.LikesToday, isLiked });
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var stall = await _context.Stalls
                .Include(s => s.Seller)
                .Include(s => s.Items)
                .Include(s => s.Links)
                .Include(s => s.Comments)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (stall == null) return NotFound();

            bool isLikedByCurrentUser = false;
            if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
            {
                isLikedByCurrentUser = await _context.StallLikes
                    .AnyAsync(l => l.StallId == id && l.UserId == userId);
            }

            ViewBag.IsLiked = isLikedByCurrentUser;
            return View(stall);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int stallId, string? authorName, string body)
        {
            var stall = await _context.Stalls.FindAsync(stallId);
            if (stall == null) return NotFound();

            if (!string.IsNullOrWhiteSpace(body))
            {
                var displayName = User.Identity?.IsAuthenticated == true
                    ? (User.Identity.Name ?? "Student")
                    : (string.IsNullOrWhiteSpace(authorName) ? "Campus Buyer" : authorName.Trim());

                _context.StallComments.Add(new StallComment
                {
                    StallId = stallId,
                    AuthorName = displayName,
                    Body = body.Trim(),
                    CreatedAt = DateTime.Now
                });

                stall.CommentsToday += 1;
                stall.UnansweredComments += 1;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Details", new { id = stallId });
        }

        [HttpGet]
        public async Task<IActionResult> Messages(int id)
        {
            var stall = await _context.Stalls
                .Include(s => s.Seller)
                .Include(s => s.Messages)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (stall == null) return NotFound();
            return View(stall);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendMessage(int stallId, string? senderName, string body)
        {
            var stall = await _context.Stalls.FindAsync(stallId);
            if (stall == null) return NotFound();

            if (!string.IsNullOrWhiteSpace(body))
            {
                int? buyerId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int uid) ? uid : null;
                var displayName = User.Identity?.IsAuthenticated == true
                    ? (User.Identity.Name ?? "Student")
                    : (string.IsNullOrWhiteSpace(senderName) ? "Campus Buyer" : senderName.Trim());

                _context.StallMessages.Add(new StallMessage
                {
                    StallId = stallId,
                    BuyerId = buyerId,
                    SenderName = displayName,
                    Body = body.Trim(),
                    IsFromSeller = false,
                    IsRead = false,
                    SentAt = DateTime.Now
                });

                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Messages", new { id = stallId });
        }
    }
}