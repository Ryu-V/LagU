using LagU.Data;
using LagU.Models;
using LagU.Services.Abstractions;

namespace LagU.Services;

public class MenuService : IMenuService
{
    private readonly AppDbContext _context;
    private readonly IStallLookup _lookup;

    public MenuService(AppDbContext context, IStallLookup lookup)
    {
        _context = context;
        _lookup = lookup;
    }

    public async Task<ServiceResult> SaveItemAsync(int sellerId, int itemId, string name, decimal price)
    {
        var stall = await _lookup.FindBySellerAsync(sellerId);
        if (stall == null) return ServiceResult.NoStall();

        int wholePrice = Convert.ToInt32(price);
        if (itemId == 0)
            stall.AddItem(name, wholePrice);
        else
            stall.UpdateItem(itemId, name, wholePrice);

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult<ItemCounts>> UpdateStatusAsync(int sellerId, int itemId, ItemStatus status)
    {
        var stall = await _lookup.FindBySellerAsync(sellerId);
        if (stall == null) return ServiceResult<ItemCounts>.NoStall();

        if (!stall.SetItemStatus(itemId, status))
            return ServiceResult<ItemCounts>.NotFound();

        await _context.SaveChangesAsync();
        return ServiceResult<ItemCounts>.Ok(new ItemCounts(stall.ItemsAvailable, stall.ItemsTotal));
    }

    public async Task<ServiceResult> DeleteItemAsync(int sellerId, int itemId)
    {
        var stall = await _lookup.FindBySellerAsync(sellerId);
        if (stall == null) return ServiceResult.NoStall();

        var removed = stall.RemoveItem(itemId);
        if (removed != null)
        {
            _context.Remove(removed);
            await _context.SaveChangesAsync();
        }

        return ServiceResult.Ok();
    }
}
