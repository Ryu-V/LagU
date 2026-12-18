using LagU.Data;
using LagU.Services.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace LagU.Services;

public class UnreadMessageCounter : IUnreadMessageCounter
{
    private readonly AppDbContext _context;
    public UnreadMessageCounter(AppDbContext context) => _context = context;

    public Task<int> ForBuyerAsync(int buyerId) =>
        _context.StallMessages.CountAsync(m => m.BuyerId == buyerId && m.IsFromSeller && !m.IsRead);

    public Task<int> ForStallAsync(int stallId) =>
        _context.StallMessages.CountAsync(m => m.StallId == stallId && !m.IsFromSeller && !m.IsRead);
}
