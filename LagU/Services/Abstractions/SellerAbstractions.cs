using LagU.Models;

namespace LagU.Services.Abstractions;

public interface IStallLookup
{
    Task<Stall?> FindBySellerAsync(int sellerId);
}

public interface IStallProfileService
{
    Task<Stall> CreateStallAsync(AppUser seller, string name, string category);
    /// <summary>Existing stall, or an unsaved draft for a valid seller. Null if the seller no longer exists.</summary>
    Task<Stall?> GetOrDraftAsync(int sellerId);
    Task<ServiceResult> SaveDetailsAsync(int sellerId, StallDetailsInput input);
}

public interface IStallStatusService
{
    Task<ServiceResult> PublishDailyPostAsync(int sellerId, DailyPostInput input);
    Task<ServiceResult<bool>> ToggleOpenAsync(int sellerId);
    Task<ServiceResult> UpdateLocationAsync(int sellerId, string spotName, string? locationNote);
    Task<ServiceResult> UpdateHoursAsync(int sellerId, TimeOnly opensAt, TimeOnly closesAt);
}

public interface IMenuService
{
    Task<ServiceResult> SaveItemAsync(int sellerId, int itemId, string name, decimal price);
    Task<ServiceResult<ItemCounts>> UpdateStatusAsync(int sellerId, int itemId, ItemStatus status);
    Task<ServiceResult> DeleteItemAsync(int sellerId, int itemId);
}

public interface ISellerDashboardService
{
    Task<SellerDashboardViewModel> BuildAsync(Stall stall);
}

public interface ISellerCommentService
{
    Task<ServiceResult<SellerDashboardViewModel>> GetCommentsAsync(int sellerId);
    Task<ServiceResult> ReplyAsync(int sellerId, int commentId, string? reply);
    Task<ServiceResult> DeleteAsync(int sellerId, int commentId);
}

public interface ISellerMessagingService
{
    Task<ServiceResult<SellerMessagesViewModel>> GetMessagesAsync(int sellerId, string? thread);
    Task<ServiceResult> ReplyAsync(int sellerId, int? buyerId, string? buyerName, string body);
}

public interface ICoverImageStorage
{
    /// <returns>Public URL of the stored image.</returns>
    Task<string> SaveAsync(UploadedFile file);
}
