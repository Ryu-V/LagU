using LagU.Services.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LagU.Controllers
{
    public class StallsController : Controller
    {
        private readonly ICurrentUser _currentUser;
        private readonly IStallBrowsingService _browsing;
        private readonly IStallLikeService _likes;
        private readonly IStallCommentService _comments;
        private readonly IBuyerMessagingService _messaging;

        public StallsController(
            ICurrentUser currentUser,
            IStallBrowsingService browsing,
            IStallLikeService likes,
            IStallCommentService comments,
            IBuyerMessagingService messaging)
        {
            _currentUser = currentUser;
            _browsing = browsing;
            _likes = likes;
            _comments = comments;
            _messaging = messaging;
        }

        //===========================================================================PUBLIC STALL BROWSING=============================================================================//
        [HttpGet]
        public IActionResult Index() => RedirectToAction(nameof(OpenToday));

        [HttpGet]
        public async Task<IActionResult> OpenToday(string? q)
        {
            var result = await _browsing.GetOpenStallsAsync(q, _currentUser.Id);

            ViewBag.LikedStallIds = result.LikedStallIds;
            ViewBag.UnreadMessagesCount = result.UnreadMessagesCount;
            ViewBag.SearchQuery = q;
            return View(result.Stalls);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var result = await _browsing.GetDetailsAsync(id, _currentUser.Id);
            if (result == null) return NotFound();

            ViewBag.IsLiked = result.IsLiked;
            ViewBag.UnreadMessagesCount = result.UnreadMessagesCount;
            return View(result.Stall);
        }

        //=============================================================================STALL ENGAGEMENT================================================================================//
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleLike(int stallId)
        {
            if (_currentUser.Id is not int userId)
                return Unauthorized(new { loginUrl = Url.Action("Login", "Account") });

            var result = await _likes.ToggleAsync(stallId, userId);
            if (result == null) return NotFound();

            return Json(new { likesToday = result.LikesToday, isLiked = result.IsLiked });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int stallId, string? authorName, string body)
        {
            if (!await _comments.AddAsync(stallId, authorName, body))
                return NotFound();

            return RedirectToAction("Details", new { id = stallId });
        }

        //=============================================================================BUYER MESSAGING=================================================================================//
        [Authorize, HttpGet]
        public Task<IActionResult> BuyerMessages(int? id) => InboxAsync(id);

        [Authorize, HttpGet]
        public Task<IActionResult> Messages(int? id) => InboxAsync(id);

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> SendBuyerMessage(int stallId, string body) =>
            SendAsync(stallId, body, nameof(BuyerMessages));

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public Task<IActionResult> SendMessage(int stallId, string body) =>
            SendAsync(stallId, body, nameof(Messages));

        private async Task<IActionResult> InboxAsync(int? activeStallId)
        {
            if (_currentUser.Id is not int buyerId)
                return RedirectToAction("Login", "Account");

            return View(await _messaging.GetInboxAsync(buyerId, activeStallId));
        }

        private async Task<IActionResult> SendAsync(int stallId, string body, string redirectAction)
        {
            if (_currentUser.Id is not int buyerId)
                return RedirectToAction("Login", "Account");

            if (!string.IsNullOrWhiteSpace(body) && !await _messaging.SendAsync(buyerId, stallId, body))
                return NotFound();

            return RedirectToAction(redirectAction, new { id = stallId });
        }
    }
}
