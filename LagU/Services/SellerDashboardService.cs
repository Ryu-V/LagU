using LagU.Data;
using LagU.Models;
using LagU.Services.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace LagU.Services;

public class SellerDashboardService : ISellerDashboardService
{
    private readonly AppDbContext _context;
    private readonly IUnreadMessageCounter _unread;

    public SellerDashboardService(AppDbContext context, IUnreadMessageCounter unread)
    {
        _context = context;
        _unread = unread;
    }

    public async Task<SellerDashboardViewModel> BuildAsync(Stall stall)
    {
        int needsReply = await _context.StallComments
            .CountAsync(c => c.StallId == stall.Id && string.IsNullOrWhiteSpace(c.SellerReply));
        int unreadMessages = await _unread.ForStallAsync(stall.Id);

        return new SellerDashboardViewModel
        {
            Stall = stall,
            NotificationCount = unreadMessages + needsReply,
            CommentsBadge = needsReply,
            MessagesBadge = unreadMessages
        };
    }
}
