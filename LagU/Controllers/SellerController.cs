using LagU.Data;
using LagU.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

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
                .Include(s => s.Comments)
                .FirstOrDefaultAsync(s => s.SellerId == sellerId);
        }
        private async Task<SellerDashboardViewModel> BuildDashboardViewModelAsync(Stall stall)
        {
            int needsReplyCount = await _context.StallComments
                .CountAsync(c => c.StallId == stall.Id && string.IsNullOrWhiteSpace(c.SellerReply));

            int unreadMessages = await _context.StallMessages
                .CountAsync(m => m.StallId == stall.Id && !m.IsFromSeller && !m.IsRead);

            return new SellerDashboardViewModel
            {
                Stall = stall,
                NotificationCount = unreadMessages + needsReplyCount,
                CommentsBadge = needsReplyCount,
                MessagesBadge = unreadMessages
            };
        }
        //===================================================================================OVERVIEW
        [HttpGet]
        public async Task<IActionResult> Start()
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idClaim, out int sellerId))
                return RedirectToAction("Login", "Account");

            var seller = await _context.Sellers.FindAsync(sellerId);
            if (seller == null)
                return RedirectToAction("Login", "Account");

            // 1. Upgrade Buyer -> Seller and refresh cookie claims if they clicked "Sell on LagU"
            if (seller.Role != "Seller")
            {
                seller.Role = "Seller";
                await _context.SaveChangesAsync();

                var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, seller.Id.ToString()),
            new Claim(ClaimTypes.Name, seller.FullName),
            new Claim(ClaimTypes.Email, seller.Email ?? ""),
            new Claim(ClaimTypes.Role, seller.Role)
        };
                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(identity));
            }

            var stall = await GetCurrentSellerStallAsync();

            // 2. If they don't have a Stall row in the DB yet, create and save one now
            if (stall == null)
            {
                stall = new Stall
                {
                    SellerId = seller.Id,
                    Name = $"{seller.FirstName}'s Stall",
                    Category = "Food",
                    IsOpen = false,
                    PostedAt = DateTime.Now
                };
                _context.Stalls.Add(stall);
                await _context.SaveChangesAsync();
                stall.Seller = seller;
            }

            // 3. Count live unread buyer messages and unanswered comments
            int unreadMessages = await _context.StallMessages
                .CountAsync(m => m.StallId == stall.Id && !m.IsFromSeller && !m.IsRead);

            var vm = new SellerDashboardViewModel
            {
                Stall = stall,
                NotificationCount = unreadMessages + stall.UnansweredComments,
                CommentsBadge = stall.UnansweredComments,
                MessagesBadge = unreadMessages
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

            return View(await BuildDashboardViewModelAsync(stall));
        }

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

            return View(await BuildDashboardViewModelAsync(stall));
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

            int needsReplyCount = stall.Comments.Count(c => string.IsNullOrWhiteSpace(c.SellerReply));
            int unreadMessages = await _context.StallMessages
                .CountAsync(m => m.StallId == stall.Id && !m.IsFromSeller && !m.IsRead);

            // Keep cached counter in sync
            if (stall.UnansweredComments != needsReplyCount)
            {
                stall.UnansweredComments = needsReplyCount;
                await _context.SaveChangesAsync();
            }

            var vm = new SellerDashboardViewModel
            {
                Stall = stall,
                NotificationCount = unreadMessages + needsReplyCount,
                CommentsBadge = needsReplyCount,
                MessagesBadge = unreadMessages
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReplyComment(int commentId, string sellerReply)
        {
            var stall = await GetCurrentSellerStallAsync();
            if (stall == null) return RedirectToAction("Login", "Account");

            var comment = stall.Comments.FirstOrDefault(c => c.Id == commentId);
            if (comment == null) return NotFound();

            comment.SellerReply = string.IsNullOrWhiteSpace(sellerReply) ? null : sellerReply.Trim();
            stall.UnansweredComments = stall.Comments.Count(c => string.IsNullOrWhiteSpace(c.SellerReply));

            await _context.SaveChangesAsync();
            TempData["SavedMessage"] = "Reply posted!";

            return RedirectToAction("Comments");
        }
        //================================================================================================================MESSAGES
        [HttpGet]
        public async Task<IActionResult> Messages(string? thread)
        {
            var stall = await GetCurrentSellerStallAsync();
            if (stall == null) return RedirectToAction("Start", "Sellers");

            var allMessages = await _context.StallMessages
                .Where(m => m.StallId == stall.Id)
                .OrderBy(m => m.SentAt)
                .ToListAsync();

            // Group messages per buyer (by BuyerId when logged in, otherwise by SenderName)
            var grouped = allMessages
                .GroupBy(m => m.BuyerId.HasValue
                    ? $"id:{m.BuyerId.Value}"
                    : $"name:{m.SenderName.Trim().ToLowerInvariant()}")
                .Select(g =>
                {
                    var ordered = g.OrderBy(m => m.SentAt).ToList();
                    var last = ordered.Last();
                    var firstBuyerMsg = ordered.FirstOrDefault(m => !m.IsFromSeller) ?? last;

                    return new SellerConversationThread
                    {
                        ConversationKey = g.Key,
                        BuyerId = firstBuyerMsg.BuyerId,
                        BuyerName = firstBuyerMsg.SenderName,
                        LastMessagePreview = last.Body,
                        LastMessageAt = last.SentAt,
                        UnreadCount = ordered.Count(m => !m.IsFromSeller && !m.IsRead),
                        Messages = ordered
                    };
                })
                .OrderByDescending(t => t.LastMessageAt)
                .ToList();

            var activeThread = !string.IsNullOrWhiteSpace(thread)
                ? grouped.FirstOrDefault(t => t.ConversationKey == thread) ?? grouped.FirstOrDefault()
                : grouped.FirstOrDefault();

            // Mark incoming buyer messages in the opened thread as read
            if (activeThread != null && activeThread.UnreadCount > 0)
            {
                var unreadItems = activeThread.Messages
                    .Where(m => !m.IsFromSeller && !m.IsRead)
                    .ToList();

                foreach (var msg in unreadItems)
                {
                    msg.IsRead = true;
                }

                await _context.SaveChangesAsync();
                activeThread.UnreadCount = 0;
            }

            var dashboardVm = await BuildDashboardViewModelAsync(stall);

            var vm = new SellerMessagesViewModel
            {
                Dashboard = dashboardVm,
                Threads = grouped,
                ActiveThread = activeThread
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendMessage(string conversationKey, int? buyerId, string buyerName, string body)
        {
            var stall = await GetCurrentSellerStallAsync();
            if (stall == null) return RedirectToAction("Login", "Account");

            if (string.IsNullOrWhiteSpace(body))
                return RedirectToAction("Messages", new { thread = conversationKey });

            var reply = new StallMessage
            {
                StallId = stall.Id,
                BuyerId = buyerId,
                SenderName = string.IsNullOrWhiteSpace(buyerName) ? "Campus Buyer" : buyerName.Trim(),
                Body = body.Trim(),
                IsFromSeller = true,
                IsRead = true,
                SentAt = DateTime.Now
            };

            _context.StallMessages.Add(reply);
            await _context.SaveChangesAsync();

            return RedirectToAction("Messages", new { thread = conversationKey });
        }

    }
}