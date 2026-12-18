using LagU.Data;
using LagU.Models;
using LagU.Services.Abstractions;

namespace LagU.Services;

public class SellerCommentService : ISellerCommentService
{
    private readonly AppDbContext _context;
    private readonly IStallLookup _lookup;
    private readonly ISellerDashboardService _dashboard;

    public SellerCommentService(AppDbContext context, IStallLookup lookup, ISellerDashboardService dashboard)
    {
        _context = context;
        _lookup = lookup;
        _dashboard = dashboard;
    }

    public async Task<ServiceResult<SellerDashboardViewModel>> GetCommentsAsync(int sellerId)
    {
        var stall = await _lookup.FindBySellerAsync(sellerId);
        if (stall == null) return ServiceResult<SellerDashboardViewModel>.NoStall();

        if (stall.SyncUnansweredComments()) // keep cached counter in sync
            await _context.SaveChangesAsync();

        return ServiceResult<SellerDashboardViewModel>.Ok(await _dashboard.BuildAsync(stall));
    }

    public async Task<ServiceResult> ReplyAsync(int sellerId, int commentId, string? reply)
    {
        var stall = await _lookup.FindBySellerAsync(sellerId);
        if (stall == null) return ServiceResult.NoStall();

        if (!stall.ReplyToComment(commentId, reply))
            return ServiceResult.NotFound();

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int sellerId, int commentId)
    {
        var stall = await _lookup.FindBySellerAsync(sellerId); // only the owner's comments are reachable
        if (stall == null) return ServiceResult.NoStall();

        var removed = stall.RemoveComment(commentId, DateTime.Today);
        if (removed == null) return ServiceResult.NotFound();

        _context.StallComments.Remove(removed);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
