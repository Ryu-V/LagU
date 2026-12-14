using System.Globalization;

namespace LagU.Models;

// =========================================================================
// 1. ENUMS
// =========================================================================

public enum ItemStatus
{
    Available,
    LowStock,
    SoldOut
}

// =========================================================================
// 2. DATABASE ENTITIES (Mapped to LagUDb tables)
// =========================================================================

/// The student user (Seller or Buyer)
public class AppUser
{
    public int Id { get; set; }
    public string Role { get; set; } = "Seller";          // "Seller" or "Buyer"
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";               // Non-nullable so Email is never NULL
    public string PasswordHash { get; set; } = "";

    public string FirstName => FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
    public string Initials =>
        string.Concat(FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => char.ToUpperInvariant(w[0])));
}

public class Stall
{
    public int Id { get; set; }
    public int SellerId { get; set; }
    public AppUser Seller { get; set; } = new();

    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public List<StallComment> Comments { get; set; } = new();
    public List<StallMessage> Messages { get; set; } = new();
    public List<StallLike> Likes { get; set; } = new();

    // ----- Where and when (Quick actions: Update location / Change opening hours) -----
    public string SpotName { get; set; } = "Campus Spot TBD";
    public string? LocationNote { get; set; }
    public string? AccentColor { get; set; } = "#6E1E2A";
    public TimeOnly? OpensAt { get; set; }
    public TimeOnly? ClosesAt { get; set; }
    public bool IsOpen { get; set; }

    // ----- Today's post -----
    public DateTime PostedAt { get; set; } = DateTime.Now;
    public string? DailyMessage { get; set; }
    public List<StallItem> Items { get; set; } = new();

    // ----- Edit stall details (photos, payments & links) -----
    public List<string> Payments { get; set; } = new();  // Cash, GCash, Maya
    public List<StallLink> Links { get; set; } = new();

    // ----- Dashboard stats -----
    public int LikesToday { get; set; }                  
    public int LikesYesterday { get; set; }              
    public int CommentsToday { get; set; }               
    public int UnansweredComments { get; set; }           

    // ----- Seller preferences for how their card looks on the Open today page -----
    public string? CoverImage { get; set; }              
    public bool ShowOwner { get; set; } = true;
    public bool ShowLocation { get; set; } = true;
    public bool ShowPayments { get; set; } = true;
    public int MaxItemsShown { get; set; } = 3;

    // ----- Computed -----
    public string Location => string.IsNullOrWhiteSpace(LocationNote) ? SpotName : $"{SpotName}, {LocationNote}";

    public string HoursText => OpensAt.HasValue && ClosesAt.HasValue ? $"{Fmt(OpensAt.Value)}–{Fmt(ClosesAt.Value)}" : "";
    public string ClosesText => ClosesAt.HasValue ? $"Closes at {Fmt(ClosesAt.Value)}" : "";

    public string StatusLine => string.Join(" · ", new[] { HoursText, Location }.Where(x => !string.IsNullOrEmpty(x)));

    public string PublicStatus => IsOpen ? "Open now"
        : OpensAt.HasValue ? $"Opens at {Fmt(OpensAt.Value)}"
        : "Closed";

    public int ItemsAvailable => Items.Count(i => i.Status == ItemStatus.Available);
    public int ItemsTotal => Items.Count;
    public int LikesDelta => LikesToday - LikesYesterday;

    private static string Fmt(TimeOnly t) => t.ToString("h:mm tt", CultureInfo.InvariantCulture);
}

public class StallItem
{
    public int Id { get; set; }
    public int StallId { get; set; }                      // Explicit non-nullable FK
    public string Name { get; set; } = "";
    public int Price { get; set; }
    public string? ImageUrl { get; set; }
    public ItemStatus Status { get; set; } = ItemStatus.Available;

    public string StatusLabel => Status switch
    {
        ItemStatus.LowStock => "Low stock",
        ItemStatus.SoldOut => "Sold out",
        _ => "Available"
    };

    public string StatusCss => Status switch
    {
        ItemStatus.LowStock => "low",
        ItemStatus.SoldOut => "sold",
        _ => ""
    };
}

public class StallLink
{
    public int Id { get; set; }
    public int StallId { get; set; }                      // Explicit non-nullable FK
    public string Label { get; set; } = "";
    public string Url { get; set; } = "";
}

public class StallComment
{
    public int Id { get; set; }
    public int StallId { get; set; }
    public Stall? Stall { get; set; }
    public string AuthorName { get; set; } = "Campus Buyer";
    public string Body { get; set; } = "";
    public string? SellerReply { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class StallMessage
{
    public int Id { get; set; }
    public int StallId { get; set; }
    public Stall? Stall { get; set; }
    public int? BuyerId { get; set; }
    public string SenderName { get; set; } = "Campus Buyer";
    public string Body { get; set; } = "";
    public bool IsFromSeller { get; set; }
    public bool IsRead { get; set; }
    public DateTime SentAt { get; set; } = DateTime.Now;
}

public class StallLike
{
    public int Id { get; set; }
    public int StallId { get; set; }
    public Stall? Stall { get; set; }
    public int UserId { get; set; }
    public DateTime LikedAt { get; set; } = DateTime.Now;
}

// =========================================================================
// 3. SELLER VIEW MODELS
// =========================================================================

public class SellerDashboardViewModel
{
    public Stall Stall { get; set; } = new();
    public AppUser Seller => Stall.Seller;

    public DateTime Now { get; set; } = DateTime.Now;

    public int NotificationCount { get; set; }
    public int CommentsBadge { get; set; }
    public int MessagesBadge { get; set; }

    public string DateLabel => Now.ToString("dddd, MMMM d", CultureInfo.InvariantCulture).ToUpperInvariant();
    public string Greeting => Now.Hour < 12 ? "Good morning" : Now.Hour < 18 ? "Good afternoon" : "Good evening";
}

public class SellerConversationThread
{
    public string ConversationKey { get; set; } = "";
    public int? BuyerId { get; set; }
    public string BuyerName { get; set; } = "Campus Buyer";
    public string LastMessagePreview { get; set; } = "";
    public DateTime LastMessageAt { get; set; }
    public int UnreadCount { get; set; }
    public List<StallMessage> Messages { get; set; } = new();
}

public class SellerMessagesViewModel
{
    public SellerDashboardViewModel Dashboard { get; set; } = new();
    public List<SellerConversationThread> Threads { get; set; } = new();
    public SellerConversationThread? ActiveThread { get; set; }
}

// =========================================================================
// 4. BUYER VIEW MODELS
// =========================================================================

public class BuyerConversationThread
{
    public int StallId { get; set; }
    public string StallName { get; set; } = "";
    public string SellerName { get; set; } = "";
    public string? CoverImage { get; set; }
    public string? AccentColor { get; set; }
    public string? Location { get; set; }
    public bool IsOpen { get; set; }
    public string LastMessagePreview { get; set; } = "";
    public DateTime LastMessageAt { get; set; }
    public int UnreadCount { get; set; }
    public List<StallMessage> Messages { get; set; } = new();
}

public class BuyerMessagesViewModel
{
    public List<BuyerConversationThread> Threads { get; set; } = new();
    public BuyerConversationThread? ActiveThread { get; set; }
    public int UnreadConversationsCount => Threads.Count(t => t.UnreadCount > 0);
}