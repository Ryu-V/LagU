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
        //==================================================================================SETUP======================================================================================//
        private readonly AppDbContext _context;

        // Initializes the controller with the database context so actions can query stalls, likes, comments, and messages.
        public StallsController(AppDbContext context)
        {
            _context = context;
        }

        //===========================================================================PUBLIC STALL BROWSING=============================================================================//

        // Redirects /Stalls to the main OpenToday feed.
        [HttpGet]
        public IActionResult Index()
        {
            return RedirectToAction(nameof(OpenToday));
        }

        // Loads currently open stalls (filtered by search query if provided) along with the logged-in user's liked stall IDs and unread reply count.
        [HttpGet]
        public async Task<IActionResult> OpenToday(string? q)
        {
            var query = _context.Stalls
                .Include(s => s.Seller)
                .Include(s => s.Items)
                .Where(s => s.IsOpen);

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim().ToLower();
                query = query.Where(s =>
                    s.Name.ToLower().Contains(term) ||
                    s.Seller.FullName.ToLower().Contains(term) ||
                    s.Category.ToLower().Contains(term) ||
                    s.SpotName.ToLower().Contains(term) ||
                    (s.LocationNote != null && s.LocationNote.ToLower().Contains(term)) ||
                    s.Items.Any(i => i.Name.ToLower().Contains(term)));
            }

            var openStalls = await query.ToListAsync();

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
            ViewBag.SearchQuery = q;
            return View(openStalls);
        }

        // Loads a single stall's full profile, menu items, links, and comments, plus the current user's like status and unread message count.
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

        //=============================================================================STALL ENGAGEMENT================================================================================//
        // Toggles a like on a stall for the logged-in user via AJAX, updates LikesToday, and returns the new count and state as JSON.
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

        // Posts a new buyer comment on a stall (using the signed-in name or guest name) and increments the stall's comment counters.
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

        //=============================================================================BUYER MESSAGING=================================================================================//
        // Opens the buyer's inbox view (BuyerMessages.cshtml) with all stall conversation threads and marks active replies as read.
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> BuyerMessages(int? id)
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idClaim, out int buyerId))
                return RedirectToAction("Login", "Account");

            var vm = await BuildBuyerMessagesViewModelAsync(buyerId, id);
            return View(vm);
        }

        // Saves a new message from the logged-in buyer to a stall and redirects back to BuyerMessages.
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

            if (!await SaveBuyerMessageAsync(buyerId, stallId, body))
                return NotFound();

            return RedirectToAction("BuyerMessages", new { id = stallId });
        }

        // Opens the buyer's inbox view (Messages.cshtml) using the same thread-building helper so routes to /Stalls/Messages continue working.
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Messages(int? id)
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idClaim, out int buyerId))
                return RedirectToAction("Login", "Account");

            var vm = await BuildBuyerMessagesViewModelAsync(buyerId, id);
            return View(vm);
        }

        // Saves a new message from the logged-in buyer to a stall and redirects back to Messages.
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

            if (!await SaveBuyerMessageAsync(buyerId, stallId, body))
                return NotFound();

            return RedirectToAction("Messages", new { id = stallId });
        }

        //=================================================================================HELPERS====================================================================================//
        // Groups all messages for a buyer into conversation threads per stall and marks unread seller replies in the active thread as read.
        private async Task<BuyerMessagesViewModel> BuildBuyerMessagesViewModelAsync(int buyerId, int? activeStallId)
        {
            var allBuyerMessages = await _context.StallMessages
                .Where(m => m.BuyerId == buyerId)
                .OrderBy(m => m.SentAt)
                .ToListAsync();

            var stallIds = allBuyerMessages.Select(m => m.StallId).Distinct().ToList();
            if (activeStallId.HasValue && activeStallId.Value > 0 && !stallIds.Contains(activeStallId.Value))
            {
                stallIds.Add(activeStallId.Value);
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

            var activeThread = activeStallId.HasValue
                ? threads.FirstOrDefault(t => t.StallId == activeStallId.Value) ?? threads.FirstOrDefault()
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

            return new BuyerMessagesViewModel
            {
                Threads = threads,
                ActiveThread = activeThread
            };
        }

        // Verifies the target stall exists and saves a new outgoing message from the logged-in buyer.
        private async Task<bool> SaveBuyerMessageAsync(int buyerId, int stallId, string body)
        {
            var stallExists = await _context.Stalls.AnyAsync(s => s.Id == stallId);
            if (!stallExists)
                return false;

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
            return true;
        }
    }

}