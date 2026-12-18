using LagU.Data;
using LagU.Services.Abstractions;

namespace LagU.Services;

public class SellerOnboardingService : ISellerOnboardingService
{
    private readonly AppDbContext _context;
    private readonly IStallLookup _lookup;
    private readonly IStallProfileService _profiles;

    public SellerOnboardingService(AppDbContext context, IStallLookup lookup, IStallProfileService profiles)
    {
        _context = context;
        _lookup = lookup;
        _profiles = profiles;
    }

    public async Task<SellerOnboardingResult?> EnsureSellerAsync(int userId)
    {
        var seller = await _context.AppUser.FindAsync(userId);
        if (seller == null) return null;

        bool roleChanged = !seller.IsSeller;
        if (roleChanged)
        {
            seller.PromoteToSeller();
            await _context.SaveChangesAsync();
        }

        var stall = await _lookup.FindBySellerAsync(seller.Id)
                    ?? await _profiles.CreateStallAsync(seller, $"{seller.FirstName}'s Stall", "Food");

        return new SellerOnboardingResult(seller, stall, roleChanged);
    }
}
