using LagU.Data;
using LagU.Services.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace LagU.Services;

public class StallBrowsingService : IStallBrowsingService
{
    private readonly AppDbContext _context;
    private readonly IStallSearchFilter _search;
    private readonly IUnreadMessageCounter _unread;

    public StallBrowsingService(AppDbContext context, IStallSearchFilter search, IUnreadMessageCounter unread)
    {
        _context = context;
        _search = search;
        _unread = unread;
    }

    public async Task<OpenStallsResult> GetOpenStallsAsync(string? query, int? userId)
    {
        var open = _context.Stalls
            .Include(s => s.Seller)
            .Include(s => s.Items)
            .Where(s => s.IsOpen);

        var stalls = await _search.Apply(open, query).ToListAsync();

        var liked = new HashSet<int>();
        int unread = 0;

        if (userId is int id)
        {
            liked = (await _context.StallLikes
                .Where(l => l.UserId == id)
                .Select(l => l.StallId)
                .ToListAsync()).ToHashSet();

            unread = await _unread.ForBuyerAsync(id);
        }

        return new OpenStallsResult(stalls, liked, unread);
    }

    public async Task<StallDetailsResult?> GetDetailsAsync(int stallId, int? userId)
    {
        var stall = await _context.Stalls
            .Include(s => s.Seller)
            .Include(s => s.Items)
            .Include(s => s.Links)
            .Include(s => s.Comments)
            .FirstOrDefaultAsync(s => s.Id == stallId);

        if (stall == null) return null;

        bool isLiked = false;
        int unread = 0;

        if (userId is int id)
        {
            isLiked = await _context.StallLikes.AnyAsync(l => l.StallId == stallId && l.UserId == id);
            unread = await _unread.ForBuyerAsync(id);
        }

        return new StallDetailsResult(stall, isLiked, unread);
    }
}
