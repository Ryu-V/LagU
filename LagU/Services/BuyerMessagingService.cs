using LagU.Data;
using LagU.Models;
using LagU.Services.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace LagU.Services;

public class BuyerMessagingService : IBuyerMessagingService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUser _user;

    public BuyerMessagingService(AppDbContext context, ICurrentUser user)
    {
        _context = context;
        _user = user;
    }

    public async Task<BuyerMessagesViewModel> GetInboxAsync(int buyerId, int? activeStallId)
    {
        var allMessages = await _context.StallMessages
            .Where(m => m.BuyerId == buyerId)
            .OrderBy(m => m.SentAt)
            .ToListAsync();

        var stallIds = allMessages.Select(m => m.StallId).Distinct().ToList();
        if (activeStallId is > 0 && !stallIds.Contains(activeStallId.Value))
            stallIds.Add(activeStallId.Value);

        var stalls = await _context.Stalls
            .Include(s => s.Seller)
            .Where(s => stallIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id);

        var threads = stallIds
            .Where(stalls.ContainsKey)
            .Select(id => BuildThread(stalls[id], allMessages.Where(m => m.StallId == id).ToList()))
            .OrderByDescending(t => t.LastMessageAt)
            .ToList();

        var active = activeStallId.HasValue
            ? threads.FirstOrDefault(t => t.StallId == activeStallId.Value) ?? threads.FirstOrDefault()
            : threads.FirstOrDefault();

        if (active is { UnreadCount: > 0 })
        {
            foreach (var msg in active.Messages.Where(m => m.IsFromSeller && !m.IsRead))
                msg.MarkRead();

            await _context.SaveChangesAsync();
            active.UnreadCount = 0;
        }

        return new BuyerMessagesViewModel { Threads = threads, ActiveThread = active };
    }

    public async Task<bool> SendAsync(int buyerId, int stallId, string body)
    {
        if (!await _context.Stalls.AnyAsync(s => s.Id == stallId))
            return false;

        var senderName = string.IsNullOrWhiteSpace(_user.Name) ? "Campus Buyer" : _user.Name.Trim();
        _context.StallMessages.Add(StallMessage.FromBuyer(stallId, buyerId, senderName, body.Trim(), DateTime.Now));

        await _context.SaveChangesAsync();
        return true;
    }

    private static BuyerConversationThread BuildThread(Stall stall, List<StallMessage> messages)
    {
        var last = messages.LastOrDefault();
        return new BuyerConversationThread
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
            UnreadCount = messages.Count(m => m.IsFromSeller && !m.IsRead),
            Messages = messages
        };
    }
}
