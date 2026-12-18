using LagU.Data;
using LagU.Models;
using LagU.Services.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace LagU.Services;

public class SellerMessagingService : ISellerMessagingService
{
    private readonly AppDbContext _context;
    private readonly IStallLookup _lookup;
    private readonly ISellerDashboardService _dashboard;

    public SellerMessagingService(AppDbContext context, IStallLookup lookup, ISellerDashboardService dashboard)
    {
        _context = context;
        _lookup = lookup;
        _dashboard = dashboard;
    }

    public async Task<ServiceResult<SellerMessagesViewModel>> GetMessagesAsync(int sellerId, string? thread)
    {
        var stall = await _lookup.FindBySellerAsync(sellerId);
        if (stall == null) return ServiceResult<SellerMessagesViewModel>.NoStall();

        var messages = await _context.StallMessages
            .Where(m => m.StallId == stall.Id)
            .OrderBy(m => m.SentAt)
            .ToListAsync();

        var threads = BuildThreads(messages);

        var active = !string.IsNullOrWhiteSpace(thread)
            ? threads.FirstOrDefault(t => t.ConversationKey == thread) ?? threads.FirstOrDefault()
            : threads.FirstOrDefault();

        if (active is { UnreadCount: > 0 })
        {
            foreach (var msg in active.Messages.Where(m => !m.IsFromSeller && !m.IsRead))
                msg.MarkRead();

            await _context.SaveChangesAsync();
            active.UnreadCount = 0;
        }

        return ServiceResult<SellerMessagesViewModel>.Ok(new SellerMessagesViewModel
        {
            Dashboard = await _dashboard.BuildAsync(stall),
            Threads = threads,
            ActiveThread = active
        });
    }

    public async Task<ServiceResult> ReplyAsync(int sellerId, int? buyerId, string? buyerName, string body)
    {
        var stall = await _lookup.FindBySellerAsync(sellerId);
        if (stall == null) return ServiceResult.NoStall();
        if (string.IsNullOrWhiteSpace(body)) return ServiceResult.Ok();

        var name = string.IsNullOrWhiteSpace(buyerName) ? "Campus Buyer" : buyerName.Trim();
        _context.StallMessages.Add(StallMessage.FromSeller(stall.Id, buyerId, name, body.Trim(), DateTime.Now));

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    // Group per buyer (BuyerId when logged in, otherwise SenderName).
    private static List<SellerConversationThread> BuildThreads(List<StallMessage> messages) =>
        messages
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
}
