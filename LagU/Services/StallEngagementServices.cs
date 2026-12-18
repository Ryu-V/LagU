using LagU.Data;
using LagU.Models;
using LagU.Services.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace LagU.Services;

public class StallLikeService : IStallLikeService
{
    private readonly AppDbContext _context;
    public StallLikeService(AppDbContext context) => _context = context;

    public async Task<LikeResult?> ToggleAsync(int stallId, int userId)
    {
        var stall = await _context.Stalls.FindAsync(stallId);
        if (stall == null) return null;

        var existing = await _context.StallLikes
            .FirstOrDefaultAsync(l => l.StallId == stallId && l.UserId == userId);

        bool isLiked;
        if (existing != null)
        {
            _context.StallLikes.Remove(existing);
            stall.RemoveLike();
            isLiked = false;
        }
        else
        {
            _context.StallLikes.Add(new StallLike(stallId, userId, DateTime.Now));
            stall.AddLike();
            isLiked = true;
        }

        await _context.SaveChangesAsync();
        return new LikeResult(stall.LikesToday, isLiked);
    }
}

public class StallCommentService : IStallCommentService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUser _user;

    public StallCommentService(AppDbContext context, ICurrentUser user)
    {
        _context = context;
        _user = user;
    }

    public async Task<bool> AddAsync(int stallId, string? guestName, string body)
    {
        var stall = await _context.Stalls.FindAsync(stallId);
        if (stall == null) return false;
        if (string.IsNullOrWhiteSpace(body)) return true;

        var displayName = _user.IsAuthenticated
            ? (_user.Name ?? "Student")
            : (string.IsNullOrWhiteSpace(guestName) ? "Campus Buyer" : guestName.Trim());

        stall.AddComment(displayName, body, DateTime.Now);

        await _context.SaveChangesAsync();
        return true;
    }
}
