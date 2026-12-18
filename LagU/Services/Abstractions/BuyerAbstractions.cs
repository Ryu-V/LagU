using System.Linq.Expressions;
using LagU.Models;

namespace LagU.Services.Abstractions;

public record OpenStallsResult(List<Stall> Stalls, HashSet<int> LikedStallIds, int UnreadMessagesCount);
public record StallDetailsResult(Stall Stall, bool IsLiked, int UnreadMessagesCount);

public interface IStallBrowsingService
{
    Task<OpenStallsResult> GetOpenStallsAsync(string? query, int? userId);
    Task<StallDetailsResult?> GetDetailsAsync(int stallId, int? userId);
}

/// <summary>Applies free-text search to a stall query.</summary>
public interface IStallSearchFilter
{
    IQueryable<Stall> Apply(IQueryable<Stall> stalls, string? text);
}

/// <summary>One searchable field. Add a new class + register it to extend search (Open/Closed).</summary>
public interface IStallSearchCriterion
{
    Expression<Func<Stall, bool>> Matches(string lowerCaseTerm);
}

public record LikeResult(int LikesToday, bool IsLiked);

public interface IStallLikeService
{
    Task<LikeResult?> ToggleAsync(int stallId, int userId);
}

public interface IStallCommentService
{
    /// <returns>false when the stall does not exist.</returns>
    Task<bool> AddAsync(int stallId, string? guestName, string body);
}

public interface IBuyerMessagingService
{
    Task<BuyerMessagesViewModel> GetInboxAsync(int buyerId, int? activeStallId);
    Task<bool> SendAsync(int buyerId, int stallId, string body);
}

public interface IUnreadMessageCounter
{
    Task<int> ForBuyerAsync(int buyerId);
    Task<int> ForStallAsync(int stallId);
}
