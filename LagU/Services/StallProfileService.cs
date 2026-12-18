using LagU.Data;
using LagU.Models;
using LagU.Services.Abstractions;

namespace LagU.Services;

public class StallProfileService : IStallProfileService
{
    private readonly AppDbContext _context;
    private readonly IStallLookup _lookup;
    private readonly ICoverImageStorage _covers;

    public StallProfileService(AppDbContext context, IStallLookup lookup, ICoverImageStorage covers)
    {
        _context = context;
        _lookup = lookup;
        _covers = covers;
    }

    public async Task<Stall> CreateStallAsync(AppUser seller, string name, string category)
    {
        var stall = new Stall(seller, name, category);
        _context.Stalls.Add(stall);
        await _context.SaveChangesAsync();
        return stall;
    }

    public async Task<Stall?> GetOrDraftAsync(int sellerId)
    {
        var stall = await _lookup.FindBySellerAsync(sellerId);
        if (stall != null) return stall;

        var seller = await _context.AppUser.FindAsync(sellerId);
        return seller == null ? null : Stall.Draft(seller);
    }

    public async Task<ServiceResult> SaveDetailsAsync(int sellerId, StallDetailsInput input)
    {
        var stall = await _lookup.FindBySellerAsync(sellerId);
        if (stall == null)
        {
            var seller = await _context.AppUser.FindAsync(sellerId);
            if (seller == null) return ServiceResult.NoStall();

            stall = Stall.Draft(seller);
            _context.Stalls.Add(stall);
        }

        var payments = string.IsNullOrWhiteSpace(input.Payments)
            ? Array.Empty<string>()
            : input.Payments.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        stall.UpdateProfile(input.Name, input.Category, input.About, payments, input.SocialUrl);

        if (input.Cover != null)
            stall.SetCoverImage(await _covers.SaveAsync(input.Cover));

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
