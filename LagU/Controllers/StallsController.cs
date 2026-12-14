using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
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
            int unreadMessagesCount = 0;

            if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
            {
                likedIds = (await _context.StallLikes
                    .Where(l => l.UserId == userId)
                    .Select(l => l.StallId)
                    .ToListAsync())
                    .ToHashSet();

                unreadMessagesCount = await _context.StallMessages
                    .CountAsync(m => m.BuyerId == userId && m.IsFromSeller && !m.IsRead);
            }

            ViewBag.LikedStallIds = likedIds;
            ViewBag.UnreadMessagesCount = unreadMessagesCount;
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
            int unreadMessagesCount = 0;

            if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
            {
                isLikedByCurrentUser = await _context.StallLikes
                    .AnyAsync(l => l.StallId == id && l.UserId == userId);

                unreadMessagesCount = await _context.StallMessages
                    .CountAsync(m => m.BuyerId == userId && m.IsFromSeller && !m.IsRead);
            }

            ViewBag.IsLiked = isLikedByCurrentUser;
            ViewBag.UnreadMessagesCount = unreadMessagesCount;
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

        // =========================================================================
        // BUYER MESSAGING (Resolves to Views/Stalls/Messages.cshtml)
        // =========================================================================

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Messages(int? id)
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idClaim, out int buyerId))
                return RedirectToAction("Login", "Account");

            var allBuyerMessages = await _context.StallMessages
                .Where(m => m.BuyerId == buyerId)
                .OrderBy(m => m.SentAt)
                .ToListAsync();

            var stallIds = allBuyerMessages.Select(m => m.StallId).Distinct().ToList();
            if (id.HasValue && id.Value > 0 && !stallIds.Contains(id.Value))
            {
                stallIds.Add(id.Value);
            }

            var stalls = await _context.Stalls
                .Include(s => s.Seller)
                .Where(s => stallIds.Contains(s.Id))
                .ToDictionaryAsync(s => s.Id);

            var threads = new List<BuyerConversationThread>();

            foreach (var stallId in stallIds)
            {
                if (!stalls.TryGetValue(stallId, out var stall))
                    continue;

                var threadMessages = allBuyerMessages
                    .Where(m => m.StallId == stallId)
                    .OrderBy(m => m.SentAt)
                    .ToList();

                var last = threadMessages.LastOrDefault();

                threads.Add(new BuyerConversationThread
                {
                    StallId = stall.Id,
                    StallName = stall.Name,
                    SellerName = stall.Seller?.FullName ?? "Campus Seller",
                    CoverImage = stall.CoverImage,
                    AccentColor = stall.AccentColor,
                    Location = stall.Location,
                    IsOpen = stall.IsOpen,
                    LastMessagePreview = last?.Body ?? $"Start a conversation with {stall.Name}",
                    LastMessageAt = last?.SentAt ?? DateTime.Now,
                    UnreadCount = threadMessages.Count(m => m.IsFromSeller && !m.IsRead),
                    Messages = threadMessages
                });
            }

            threads = threads
                .OrderByDescending(t => t.LastMessageAt)
                .ToList();

            var activeThread = id.HasValue
                ? threads.FirstOrDefault(t => t.StallId == id.Value) ?? threads.FirstOrDefault()
                : threads.FirstOrDefault();

            if (activeThread != null && activeThread.UnreadCount > 0)
            {
                var unreadReplies = activeThread.Messages
                    .Where(m => m.IsFromSeller && !m.IsRead)
                    .ToList();

                foreach (var msg in unreadReplies)
                {
                    msg.IsRead = true;
                }

                await _context.SaveChangesAsync();
                activeThread.UnreadCount = 0;
            }

            var vm = new BuyerMessagesViewModel
            {
                Threads = threads,
                ActiveThread = activeThread
            };

            return View(vm);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendMessage(int stallId, string body)
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idClaim, out int buyerId))
                return RedirectToAction("Login", "Account");

            if (string.IsNullOrWhiteSpace(body))
                return RedirectToAction("Messages", new { id = stallId });

            var stallExists = await _context.Stalls.AnyAsync(s => s.Id == stallId);
            if (!stallExists)
                return NotFound();

            var buyerName = string.IsNullOrWhiteSpace(User.Identity?.Name)
                ? "Campus Buyer"
                : User.Identity!.Name!.Trim();

            var message = new StallMessage
            {
                StallId = stallId,
                BuyerId = buyerId,
                SenderName = buyerName,
                Body = body.Trim(),
                IsFromSeller = false,
                IsRead = false,
                SentAt = DateTime.Now
            };

            _context.StallMessages.Add(message);
            await _context.SaveChangesAsync();

            return RedirectToAction("Messages", new { id = stallId });
        }
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> BuyerMessages(int? id)
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idClaim, out int buyerId))
                return RedirectToAction("Login", "Account");

            var allBuyerMessages = await _context.StallMessages
                .Where(m => m.BuyerId == buyerId)
                .OrderBy(m => m.SentAt)
                .ToListAsync();

            var stallIds = allBuyerMessages.Select(m => m.StallId).Distinct().ToList();
            if (id.HasValue && id.Value > 0 && !stallIds.Contains(id.Value))
            {
                stallIds.Add(id.Value);
            }

            var stalls = await _context.Stalls
                .Include(s => s.Seller)
                .Where(s => stallIds.Contains(s.Id))
                .ToDictionaryAsync(s => s.Id);

            var threads = new List<BuyerConversationThread>();

            foreach (var stallId in stallIds)
            {
                if (!stalls.TryGetValue(stallId, out var stall))
                    continue;

                var threadMessages = allBuyerMessages
                    .Where(m => m.StallId == stallId)
                    .OrderBy(m => m.SentAt)
                    .ToList();

                var last = threadMessages.LastOrDefault();

                threads.Add(new BuyerConversationThread
                {
                    StallId = stall.Id,
                    StallName = stall.Name,
                    SellerName = stall.Seller?.FullName ?? "Campus Seller",
                    CoverImage = stall.CoverImage,
                    AccentColor = stall.AccentColor,
                    Location = stall.Location,
                    IsOpen = stall.IsOpen,
                    LastMessagePreview = last?.Body ?? $"Start a conversation with {stall.Name}",
                    LastMessageAt = last?.SentAt ?? DateTime.Now,
                    UnreadCount = threadMessages.Count(m => m.IsFromSeller && !m.IsRead),
                    Messages = threadMessages
                });
            }

            threads = threads
                .OrderByDescending(t => t.LastMessageAt)
                .ToList();

            var activeThread = id.HasValue
                ? threads.FirstOrDefault(t => t.StallId == id.Value) ?? threads.FirstOrDefault()
                : threads.FirstOrDefault();

            if (activeThread != null && activeThread.UnreadCount > 0)
            {
                var unreadReplies = activeThread.Messages
                    .Where(m => m.IsFromSeller && !m.IsRead)
                    .ToList();

                foreach (var msg in unreadReplies)
                {
                    msg.IsRead = true;
                }

                await _context.SaveChangesAsync();
                activeThread.UnreadCount = 0;
            }

            var vm = new BuyerMessagesViewModel
            {
                Threads = threads,
                ActiveThread = activeThread
            };

            return View(vm);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendBuyerMessage(int stallId, string body)
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idClaim, out int buyerId))
                return RedirectToAction("Login", "Account");

            if (string.IsNullOrWhiteSpace(body))
                return RedirectToAction("BuyerMessages", new { id = stallId });

            var stallExists = await _context.Stalls.AnyAsync(s => s.Id == stallId);
            if (!stallExists)
                return NotFound();

            var buyerName = string.IsNullOrWhiteSpace(User.Identity?.Name)
                ? "Campus Buyer"
                : User.Identity!.Name!.Trim();

            var message = new StallMessage
            {
                StallId = stallId,
                BuyerId = buyerId,
                SenderName = buyerName,
                Body = body.Trim(),
                IsFromSeller = false,
                IsRead = false,
                SentAt = DateTime.Now
            };

            _context.StallMessages.Add(message);
            await _context.SaveChangesAsync();

            return RedirectToAction("BuyerMessages", new { id = stallId });
        }
    }

}