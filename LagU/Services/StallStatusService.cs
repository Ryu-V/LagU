using LagU.Data;
using LagU.Services.Abstractions;

namespace LagU.Services;

public class StallStatusService : IStallStatusService
{
    private readonly AppDbContext _context;
    private readonly IStallLookup _lookup;

    public StallStatusService(AppDbContext context, IStallLookup lookup)
    {
        _context = context;
        _lookup = lookup;
    }

    public async Task<ServiceResult> PublishDailyPostAsync(int sellerId, DailyPostInput input)
    {
        var stall = await _lookup.FindBySellerAsync(sellerId);
        if (stall == null) return ServiceResult.NoStall();

        stall.PublishDailyPost(input.CampusLocation, input.OpensAt, input.ClosesAt, input.DailyMessage, DateTime.Now);

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult<bool>> ToggleOpenAsync(int sellerId)
    {
        var stall = await _lookup.FindBySellerAsync(sellerId);
        if (stall == null) return ServiceResult<bool>.NoStall();

        bool isOpen = stall.ToggleOpen();
        await _context.SaveChangesAsync();
        return ServiceResult<bool>.Ok(isOpen);
    }

    public async Task<ServiceResult> UpdateLocationAsync(int sellerId, string spotName, string? locationNote)
    {
        var stall = await _lookup.FindBySellerAsync(sellerId);
        if (stall == null) return ServiceResult.NoStall();

        stall.UpdateLocation(spotName, locationNote);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateHoursAsync(int sellerId, TimeOnly opensAt, TimeOnly closesAt)
    {
        var stall = await _lookup.FindBySellerAsync(sellerId);
        if (stall == null) return ServiceResult.NoStall();

        stall.UpdateHours(opensAt, closesAt);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
