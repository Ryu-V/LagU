using LagU.Services.Abstractions;
using LagU.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LagU.Controllers
{
    [Authorize]
    public class SellersController : Controller
    {
        private readonly ICurrentUser _currentUser;
        private readonly IAuthSession _session;
        private readonly ISellerOnboardingService _onboarding;
        private readonly IStallProfileService _profile;
        private readonly IStallStatusService _status;
        private readonly IMenuService _menu;
        private readonly ISellerDashboardService _dashboard;
        private readonly ISellerCommentService _comments;
        private readonly ISellerMessagingService _messaging;

        public SellersController(
            ICurrentUser currentUser,
            IAuthSession session,
            ISellerOnboardingService onboarding,
            IStallProfileService profile,
            IStallStatusService status,
            IMenuService menu,
            ISellerDashboardService dashboard,
            ISellerCommentService comments,
            ISellerMessagingService messaging)
        {
            _currentUser = currentUser;
            _session = session;
            _onboarding = onboarding;
            _profile = profile;
            _status = status;
            _menu = menu;
            _dashboard = dashboard;
            _comments = comments;
            _messaging = messaging;
        }

        private IActionResult ToLogin() => RedirectToAction("Login", "Account");

        //==============================================================================SELLER PAGES===================================================================================//
        [HttpGet]
        public async Task<IActionResult> Start()
        {
            if (_currentUser.Id is not int sellerId) return ToLogin();

            var onboarding = await _onboarding.EnsureSellerAsync(sellerId);
            if (onboarding == null) return ToLogin();

            if (onboarding.RoleChanged) // refresh cookie claims after Buyer -> Seller upgrade
                await _session.SignInAsync(onboarding.Seller, persistent: false);

            return View(await _dashboard.BuildAsync(onboarding.Stall));
        }

        [HttpGet]
        public Task<IActionResult> MyStall() => DashboardPageAsync();

        [HttpGet]
        public Task<IActionResult> DailyPost() => DashboardPageAsync();

        private async Task<IActionResult> DashboardPageAsync()
        {
            if (_currentUser.Id is not int sellerId) return ToLogin();

            var stall = await _profile.GetOrDraftAsync(sellerId);
            if (stall == null) return ToLogin();

            return View(await _dashboard.BuildAsync(stall));
        }

        //=========================================================================STALL PROFILE & STATUS==============================================================================//
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveStallDetails(
            string name, string category, string? about, string? payments, string? socialUrl, IFormFile? coverFile)
        {
            if (_currentUser.Id is not int sellerId) return ToLogin();

            await using var coverStream = coverFile is { Length: > 0 } ? coverFile.OpenReadStream() : null;
            var cover = coverStream is null ? null : new UploadedFile(coverStream, coverFile!.FileName);

            var result = await _profile.SaveDetailsAsync(
                sellerId, new StallDetailsInput(name, category, about, payments, socialUrl, cover));

            if (!result.IsOk) return ToLogin();

            TempData["SavedMessage"] = "Stall details saved!";
            return RedirectToAction("MyStall");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PublishDailyPost(
            string campusLocation, TimeOnly? opensAt, TimeOnly? closesAt, string? dailyMessage)
        {
            if (_currentUser.Id is not int sellerId) return ToLogin();

            var result = await _status.PublishDailyPostAsync(
                sellerId, new DailyPostInput(campusLocation, opensAt, closesAt, dailyMessage));

            return result.IsOk ? RedirectToAction("OpenToday", "Stalls") : ToLogin();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleOpen()
        {
            if (_currentUser.Id is not int sellerId) return Unauthorized();

            var result = await _status.ToggleOpenAsync(sellerId);
            return result.IsOk ? Json(new { isOpen = result.Value }) : Unauthorized();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateLocation(string spotName, string? locationNote)
        {
            if (_currentUser.Id is not int sellerId) return ToLogin();

            var result = await _status.UpdateLocationAsync(sellerId, spotName, locationNote);
            return result.IsOk ? RedirectToAction("Start") : ToLogin();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateHours(TimeOnly opensAt, TimeOnly closesAt)
        {
            if (_currentUser.Id is not int sellerId) return ToLogin();

            var result = await _status.UpdateHoursAsync(sellerId, opensAt, closesAt);
            return result.IsOk ? RedirectToAction("Start") : ToLogin();
        }

        //===============================================================================MENU ITEMS====================================================================================//
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveItem(int id, string name, decimal price)
        {
            if (_currentUser.Id is not int sellerId) return ToLogin();

            var result = await _menu.SaveItemAsync(sellerId, id, name, price);
            return result.IsOk ? RedirectToAction("Start") : ToLogin();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateItemStatus(int itemId, ItemStatus status)
        {
            if (_currentUser.Id is not int sellerId) return Unauthorized();

            var result = await _menu.UpdateStatusAsync(sellerId, itemId, status);
            return result.Status switch
            {
                ServiceStatus.Ok => Json(new { availableCount = result.Value!.Available, totalCount = result.Value.Total }),
                ServiceStatus.NotFound => NotFound(),
                _ => Unauthorized()
            };
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteItem(int id)
        {
            if (_currentUser.Id is not int sellerId) return ToLogin();

            var result = await _menu.DeleteItemAsync(sellerId, id);
            return result.IsOk ? RedirectToAction("Start") : ToLogin();
        }

        //===========================================================================COMMENTS & MESSAGES===============================================================================//
        [HttpGet]
        public async Task<IActionResult> Comments()
        {
            if (_currentUser.Id is not int sellerId) return ToLogin();

            var result = await _comments.GetCommentsAsync(sellerId);
            return result.IsOk ? View(result.Value) : RedirectToAction("Start", "Sellers");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReplyComment(int commentId, string sellerReply)
        {
            if (_currentUser.Id is not int sellerId) return ToLogin();

            var result = await _comments.ReplyAsync(sellerId, commentId, sellerReply);
            switch (result.Status)
            {
                case ServiceStatus.NoStall: return ToLogin();
                case ServiceStatus.NotFound: return NotFound();
            }

            TempData["SavedMessage"] = "Reply posted!";
            return RedirectToAction("Comments");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteComment(int commentId, int? stallId)
        {
            if (_currentUser.Id is not int sellerId) return ToLogin();

            var result = await _comments.DeleteAsync(sellerId, commentId);
            switch (result.Status)
            {
                case ServiceStatus.NoStall: return ToLogin();
                case ServiceStatus.NotFound: return NotFound();
            }

            TempData["SavedMessage"] = "Comment deleted.";

            // Deleted from the public stall page -> go back there; otherwise back to the seller Comments page.
            return stallId.HasValue
                ? RedirectToAction("Details", "Stalls", new { id = stallId.Value }, "comments")
                : RedirectToAction("Comments");
        }

        [HttpGet]
        public async Task<IActionResult> Messages(string? thread)
        {
            if (_currentUser.Id is not int sellerId) return ToLogin();

            var result = await _messaging.GetMessagesAsync(sellerId, thread);
            return result.IsOk ? View(result.Value) : RedirectToAction("Start", "Sellers");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendMessage(string conversationKey, int? buyerId, string buyerName, string body)
        {
            if (_currentUser.Id is not int sellerId) return ToLogin();

            var result = await _messaging.ReplyAsync(sellerId, buyerId, buyerName, body);
            return result.IsOk
                ? RedirectToAction("Messages", new { thread = conversationKey })
                : ToLogin();
        }
    }
}
