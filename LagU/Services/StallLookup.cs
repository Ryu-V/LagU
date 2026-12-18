using LagU.Data;
using LagU.Models;
using LagU.Services.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace LagU.Services;

public class StallLookup : IStallLookup
{
    private readonly AppDbContext _context;
    public StallLookup(AppDbContext context) => _context = context;

    public Task<Stall?> FindBySellerAsync(int sellerId) =>
        _context.Stalls
            .Include(s => s.Seller)
            .Include(s => s.Items)
            .Include(s => s.Links)
            .Include(s => s.Comments)
            .FirstOrDefaultAsync(s => s.SellerId == sellerId);
}
