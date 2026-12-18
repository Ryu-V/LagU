using System.Globalization;

namespace LagU.Models;

// =========================================================================
// 1. ENUMS & CONSTANTS
// =========================================================================

public enum ItemStatus
{
    Available,
    LowStock,
    SoldOut
}

/// Single source of truth for role names (replaces scattered "Seller"/"Buyer" strings).
/// Stored as text, so no database migration is needed.
public static class UserRoles
{
    public const string Seller = "Seller";
    public const string Buyer = "Buyer";
}

// =========================================================================
// 2. BASE CLASSES  (INHERITANCE: shared identity & ownership live in one place)
// =========================================================================

public abstract class Entity
{
    public int Id { get; protected set; }
}

/// Anything that belongs to a stall (items, links, comments, messages, likes).
public abstract class StallOwnedEntity : Entity
{
    public int StallId { get; protected set; }
}

// =========================================================================
// 3. DATABASE ENTITIES  (ENCAPSULATION: state changes go through methods)
// =========================================================================

/// The student user (Seller or Buyer)
public class AppUser : Entity
{
    private AppUser() { }   // for EF Core
    public static AppUser Empty() => new();

    public AppUser(string fullName, string email, string role)
    {
        FullName = fullName.Trim();
        Email = email.Trim().ToLowerInvariant();
        Role = role == UserRoles.Seller ? UserRoles.Seller : UserRoles.Buyer;
    }
                    // placeholder for views with no model


    public string Role { get; private set; } = UserRoles.Seller;
    public string FullName { get; private set; } = "";
    public string Email { get; private set; } = "";         // Non-nullable so Email is never NULL
    public string PasswordHash { get; private set; } = "";

    public bool IsSeller => Role == UserRoles.Seller;

    public void SetPasswordHash(string hash) => PasswordHash = hash;
    public void PromoteToSeller() => Role = UserRoles.Seller;

    public string FirstName => FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
    public string Initials =>
        string.Concat(FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => char.ToUpperInvariant(w[0])));
}


public class Stall : Entity
{
    private Stall() { }                                    // for EF Core
    public static Stall Empty() => new() { Seller = AppUser.Empty() };   // placeholder for views with no model// for EF Core

    public Stall(AppUser seller, string name, string category)
    {
        Seller = seller ?? throw new ArgumentNullException(nameof(seller));
        SellerId = seller.Id;
        Name = name;
        Category = category;
    }

    /// An unsaved, empty stall used to render forms for a seller who has none yet.
    public static Stall Draft(AppUser seller) => new(seller, "", "");

    public int SellerId { get; private set; }
    public AppUser Seller { get; private set; } = null!;

    public string Name { get; private set; } = "";
    public string Category { get; private set; } = "";
    public List<StallComment> Comments { get; private set; } = new();
    public List<StallMessage> Messages { get; private set; } = new();
    public List<StallLike> Likes { get; private set; } = new();

    // ----- Where and when -----
    public string SpotName { get; private set; } = "Campus Spot TBD";
    public string? LocationNote { get; private set; }
    public TimeOnly? OpensAt { get; private set; }
    public TimeOnly? ClosesAt { get; private set; }
    public bool IsOpen { get; private set; }

    // ----- Today's post -----
    public DateTime PostedAt { get; private set; } = DateTime.Now;
    public string? DailyMessage { get; private set; }
    public List<StallItem> Items { get; private set; } = new();

    // ----- Stall details (payments & links) -----
    public List<string> Payments { get; private set; } = new();  // Cash, GCash, Maya
    public List<StallLink> Links { get; private set; } = new();

    // ----- Dashboard stats (only the stall itself may change these) -----
    public int LikesToday { get; private set; }
    public int CommentsToday { get; private set; }
    public int UnansweredComments { get; private set; }
    public string? CoverImage { get; private set; }

    // ----- Plain preferences / data with no business rules -----
    public int LikesYesterday { get; set; }
    public string? AccentColor { get; set; } = "#6E1E2A";
    public bool ShowOwner { get; set; } = true;
    public bool ShowLocation { get; set; } = true;
    public bool ShowPayments { get; set; } = true;
    public int MaxItemsShown { get; set; } = 3;

    // ======================= BEHAVIOUR =======================

    // --- profile ---
    public void UpdateProfile(string name, string category, string? about, IEnumerable<string> payments, string? socialUrl)
    {
        Name = name.Trim();
        Category = category;
        DailyMessage = string.IsNullOrWhiteSpace(about) ? null : about.Trim();
        Payments = payments.ToList();

        Links.Clear();
        if (!string.IsNullOrWhiteSpace(socialUrl))
            Links.Add(new StallLink(Id, "Social", socialUrl.Trim()));
    }

    public void SetCoverImage(string url) => CoverImage = url;

    // --- open / close / where / when ---
    public void PublishDailyPost(string? campusLocation, TimeOnly? opensAt, TimeOnly? closesAt, string? dailyMessage, DateTime now)
    {
        var parts = (campusLocation ?? "").Split(',', 2, StringSplitOptions.TrimEntries);
        SpotName = parts[0];
        LocationNote = parts.Length > 1 ? parts[1] : null;
        OpensAt = opensAt;
        ClosesAt = closesAt;
        DailyMessage = dailyMessage;
        IsOpen = true;
        PostedAt = now;
    }

    public bool ToggleOpen()
    {
        IsOpen = !IsOpen;
        return IsOpen;
    }

    public void UpdateLocation(string spotName, string? locationNote)
    {
        SpotName = spotName.Trim();
        LocationNote = string.IsNullOrWhiteSpace(locationNote) ? null : locationNote.Trim();
    }

    public void UpdateHours(TimeOnly opensAt, TimeOnly closesAt)
    {
        OpensAt = opensAt;
        ClosesAt = closesAt;
    }

    // --- likes (rule: never below zero) ---
    public void AddLike() => LikesToday++;
    public void RemoveLike() => LikesToday = Math.Max(0, LikesToday - 1);

    // --- comments (rule: counters stay consistent with the list) ---
    public StallComment AddComment(string authorName, string body, DateTime now)
    {
        var comment = new StallComment(Id, authorName, body.Trim(), now);
        Comments.Add(comment);
        CommentsToday++;
        UnansweredComments++;
        return comment;
    }

    public bool ReplyToComment(int commentId, string? reply)
    {
        var comment = Comments.FirstOrDefault(c => c.Id == commentId);
        if (comment == null) return false;

        comment.Reply(reply);
        SyncUnansweredComments();
        return true;
    }

    public StallComment? RemoveComment(int commentId, DateTime today)
    {
        var comment = Comments.FirstOrDefault(c => c.Id == commentId);
        if (comment == null) return null;

        Comments.Remove(comment);
        SyncUnansweredComments();
        if (comment.CreatedAt.Date == today.Date)
            CommentsToday = Math.Max(0, CommentsToday - 1);

        return comment;
    }

    /// Recounts unanswered comments. Returns true if the cached counter was wrong.
    public bool SyncUnansweredComments()
    {
        int actual = Comments.Count(c => !c.HasReply);
        if (UnansweredComments == actual) return false;

        UnansweredComments = actual;
        return true;
    }

    // --- menu items ---
    public StallItem AddItem(string name, int price)
    {
        var item = new StallItem(Id, name.Trim(), price);
        Items.Add(item);
        return item;
    }

    public bool UpdateItem(int itemId, string name, int price)
    {
        var item = Items.FirstOrDefault(i => i.Id == itemId);
        if (item == null) return false;

        item.Update(name, price);
        return true;
    }

    public bool SetItemStatus(int itemId, ItemStatus status)
    {
        var item = Items.FirstOrDefault(i => i.Id == itemId);
        if (item == null) return false;

        item.SetStatus(status);
        return true;
    }

    public StallItem? RemoveItem(int itemId)
    {
        var item = Items.FirstOrDefault(i => i.Id == itemId);
        if (item != null) Items.Remove(item);
        return item;
    }

    // ======================= COMPUTED =======================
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

public class StallItem : StallOwnedEntity
{
    private StallItem() { }                                 // for EF Core

    public StallItem(int stallId, string name, int price)
    {
        StallId = stallId;
        Name = name;
        Price = price;
    }

    public string Name { get; private set; } = "";
    public int Price { get; private set; }
    public ItemStatus Status { get; private set; } = ItemStatus.Available;
    public string? ImageUrl { get; set; }

    public void Update(string name, int price)
    {
        Name = name.Trim();
        Price = price;
    }

    public void SetStatus(ItemStatus status) => Status = status;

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

public class StallLink : StallOwnedEntity
{
    private StallLink() { }                                 // for EF Core

    public StallLink(int stallId, string label, string url)
    {
        StallId = stallId;
        Label = label;
        Url = url;
    }

    public string Label { get; private set; } = "";
    public string Url { get; private set; } = "";
}

public class StallComment : StallOwnedEntity
{
    private StallComment() { }                              // for EF Core

    public StallComment(int stallId, string authorName, string body, DateTime createdAt)
    {
        StallId = stallId;
        AuthorName = authorName;
        Body = body;
        CreatedAt = createdAt;
    }

    public Stall? Stall { get; private set; }
    public string AuthorName { get; private set; } = "Campus Buyer";
    public string Body { get; private set; } = "";
    public string? SellerReply { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.Now;

    public bool HasReply => !string.IsNullOrWhiteSpace(SellerReply);

    public void Reply(string? reply) =>
        SellerReply = string.IsNullOrWhiteSpace(reply) ? null : reply.Trim();
}

public class StallMessage : StallOwnedEntity
{
    private StallMessage() { }                              // for EF Core

    public static StallMessage FromBuyer(int stallId, int buyerId, string senderName, string body, DateTime sentAt) => new()
    {
        StallId = stallId,
        BuyerId = buyerId,
        SenderName = senderName,
        Body = body,
        IsFromSeller = false,
        IsRead = false,
        SentAt = sentAt
    };

    public static StallMessage FromSeller(int stallId, int? buyerId, string buyerName, string body, DateTime sentAt) => new()
    {
        StallId = stallId,
        BuyerId = buyerId,
        SenderName = buyerName,
        Body = body,
        IsFromSeller = true,
        IsRead = true,
        SentAt = sentAt
    };

    public Stall? Stall { get; private set; }
    public int? BuyerId { get; private set; }
    public string SenderName { get; private set; } = "Campus Buyer";
    public string Body { get; private set; } = "";
    public bool IsFromSeller { get; private set; }
    public bool IsRead { get; private set; }
    public DateTime SentAt { get; private set; } = DateTime.Now;

    public void MarkRead() => IsRead = true;
}

public class StallLike : StallOwnedEntity
{
    private StallLike() { }                                 // for EF Core

    public StallLike(int stallId, int userId, DateTime likedAt)
    {
        StallId = stallId;
        UserId = userId;
        LikedAt = likedAt;
    }

    public Stall? Stall { get; private set; }
    public int UserId { get; private set; }
    public DateTime LikedAt { get; private set; } = DateTime.Now;
}

// =========================================================================
// 4. VIEW MODELS  (plain data carriers, so public setters are fine)
// =========================================================================

/// Shared shape of an inbox thread. INHERITANCE + POLYMORPHISM: each thread decides its own title.
public abstract class ConversationThread
{
    public string LastMessagePreview { get; set; } = "";
    public DateTime LastMessageAt { get; set; }
    public int UnreadCount { get; set; }
    public List<StallMessage> Messages { get; set; } = new();

    public abstract string DisplayName { get; }
}

public class SellerDashboardViewModel
{
    public Stall Stall { get; set; } = null!;
    public AppUser Seller => Stall.Seller;

    public DateTime Now { get; set; } = DateTime.Now;

    public int NotificationCount { get; set; }
    public int CommentsBadge { get; set; }
    public int MessagesBadge { get; set; }

    public string DateLabel => Now.ToString("dddd, MMMM d", CultureInfo.InvariantCulture).ToUpperInvariant();
    public string Greeting => Now.Hour < 12 ? "Good morning" : Now.Hour < 18 ? "Good afternoon" : "Good evening";
}

public class SellerConversationThread : ConversationThread
{
    public string ConversationKey { get; set; } = "";
    public int? BuyerId { get; set; }
    public string BuyerName { get; set; } = "Campus Buyer";

    public override string DisplayName => BuyerName;
}

public class SellerMessagesViewModel
{
    public SellerDashboardViewModel Dashboard { get; set; } = new();
    public List<SellerConversationThread> Threads { get; set; } = new();
    public SellerConversationThread? ActiveThread { get; set; }
}

public class BuyerConversationThread : ConversationThread
{
    public int StallId { get; set; }
    public string StallName { get; set; } = "";
    public string SellerName { get; set; } = "";
    public string? CoverImage { get; set; }
    public string? AccentColor { get; set; }
    public string? Location { get; set; }
    public bool IsOpen { get; set; }

    public override string DisplayName => StallName;
}

public class BuyerMessagesViewModel
{
    public List<BuyerConversationThread> Threads { get; set; } = new();
    public BuyerConversationThread? ActiveThread { get; set; }
    public int UnreadConversationsCount => Threads.Count(t => t.UnreadCount > 0);
}
