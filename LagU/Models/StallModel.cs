using System.Globalization;

namespace LagU.Models;

public enum ItemStatus
{
    Available,
    LowStock,
    SoldOut
}

/// <summary>The student seller (sidebar profile: "Mika Santos / Bowl & Bloom").</summary>
public class Seller
{
    public string Role { get; set; } = "Seller";          // "Seller" or "Buyer"
    public string PasswordHash { get; set; } = "";
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string? Email { get; set; }

    public string FirstName => FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";

    /// <summary>"Mika Santos" -> "MS" (the avatar bubble).</summary>
    public string Initials =>
        string.Concat(FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => char.ToUpperInvariant(w[0])));
}

/// <summary>One item in today's post. Status is the Available / Low stock / Sold out switch.</summary>
public class StallItem
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Price { get; set; }                       // whole pesos, shown as ₱95
    public string? ImageUrl { get; set; }                // thumbnail on the dashboard
    public ItemStatus Status { get; set; } = ItemStatus.Available;

    public string StatusLabel => Status switch
    {
        ItemStatus.LowStock => "Low stock",
        ItemStatus.SoldOut => "Sold out",
        _ => "Available"
    };

    /// <summary>CSS modifier used by the .tag badge ("" = green, "low" = amber, "sold" = red).</summary>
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
    public string Label { get; set; } = "";              
    public string Url { get; set; } = ""; // e.g. "Instagram"
}

/// <summary>
/// A seller's stall and today's post. Used by the public "Open today" page (one card per stall)
/// and by the seller dashboard (Overview).
/// </summary>
public class Stall
{
    public int Id { get; set; }
    public int SellerId { get; set; }
    public Seller Seller { get; set; } = new();

    public string Name { get; set; } = "";               // "Bowl & Bloom"
    public string Category { get; set; } = "";           // Food, Drinks, Crafts, Thrift

    // ----- Where and when (Quick actions: Update location / Change opening hours) -----
    public string SpotName { get; set; } = "";           // "Spot B3"
    public string? LocationNote { get; set; }            // "near the Library"
    public TimeOnly? OpensAt { get; set; }               // 10:30
    public TimeOnly? ClosesAt { get; set; }              // 16:30

    /// <summary>The Open / Closed switch on the dashboard banner ("Your stall is Open today").</summary>
    public bool IsOpen { get; set; }

    // ----- Today's post -----
    public DateTime PostedAt { get; set; } = DateTime.Now;
    public string? DailyMessage { get; set; }
    public List<StallItem> Items { get; set; } = new();

    // ----- Edit stall details (photos, payments & links) -----
    public List<string> Payments { get; set; } = new();  // Cash, GCash, Maya
    public List<StallLink> Links { get; set; } = new();

    // ----- Dashboard stats -----
    public int LikesToday { get; set; }                  // 128
    public int LikesYesterday { get; set; }              // 104  -> "+24 since yesterday"
    public int CommentsToday { get; set; }               // 16
    public int UnansweredComments { get; set; }          // 4    -> "4 need a reply"

    // ----- Seller preferences for how their card looks on the Open today page -----
    public string? CoverImage { get; set; }              // null = plain colour card with the stall's initial
    public string? AccentColor { get; set; }             // "#RRGGBB" used when there is no cover image
    public bool ShowOwner { get; set; } = true;
    public bool ShowLocation { get; set; } = true;
    public bool ShowPayments { get; set; } = true;
    public int MaxItemsShown { get; set; } = 3;          // 0 = hide the item list

    // ----- Computed -----
    public string Location => string.IsNullOrWhiteSpace(LocationNote) ? SpotName : $"{SpotName}, {LocationNote}";

    public string HoursText => OpensAt.HasValue && ClosesAt.HasValue ? $"{Fmt(OpensAt.Value)}–{Fmt(ClosesAt.Value)}" : "";
    public string ClosesText => ClosesAt.HasValue ? $"Closes at {Fmt(ClosesAt.Value)}" : "";

    /// <summary>Banner line: "10:30 AM–4:30 PM · Spot B3, near the Library".</summary>
    public string StatusLine => string.Join(" · ", new[] { HoursText, Location }.Where(x => !string.IsNullOrEmpty(x)));

    /// <summary>Badge on the public card: "Open now", "Opens at 1:00 PM" or "Closed".</summary>
    public string PublicStatus => IsOpen ? "Open now"
        : OpensAt.HasValue ? $"Opens at {Fmt(OpensAt.Value)}"
        : "Closed";

    public int ItemsAvailable => Items.Count(i => i.Status == ItemStatus.Available);   // "2 / 4"
    public int ItemsTotal => Items.Count;
    public int LikesDelta => LikesToday - LikesYesterday;                              // "+24"

    private static string Fmt(TimeOnly t) => t.ToString("h:mm tt", CultureInfo.InvariantCulture);
}

/// <summary>Everything the seller dashboard (Overview) shows.</summary>
public class SellerDashboardViewModel
{
    public Stall Stall { get; set; } = new();
    public Seller Seller => Stall.Seller;

    public DateTime Now { get; set; } = DateTime.Now;

    // Sidebar / header badges
    public int NotificationCount { get; set; }           // bell: 3
    public int CommentsBadge { get; set; }               // sidebar Comments: 4
    public int MessagesBadge { get; set; }               // sidebar Messages: 2

    public string DateLabel => Now.ToString("dddd, MMMM d", CultureInfo.InvariantCulture).ToUpperInvariant();
    public string Greeting => Now.Hour < 12 ? "Good morning" : Now.Hour < 18 ? "Good afternoon" : "Good evening";
}