using LagU.Models;

namespace LagU.Services.Abstractions;

/// <summary>Who is making the current request.</summary>
public interface ICurrentUser
{
    int? Id { get; }
    string? Name { get; }
    bool IsAuthenticated { get; }
}

/// <summary>Creates / destroys the login session (cookie today, JWT tomorrow).</summary>
public interface IAuthSession
{
    Task SignInAsync(AppUser user, bool persistent);
    Task SignOutAsync();
}

public interface IAccountService
{
    Task<OperationResult<AppUser>> RegisterAsync(RegisterModel model);
    Task<OperationResult<AppUser>> AuthenticateAsync(LoginModel model);
}

public record SellerOnboardingResult(AppUser Seller, Stall Stall, bool RoleChanged);

public interface ISellerOnboardingService
{
    /// <summary>Upgrades Buyer->Seller if needed and guarantees a stall row exists. Null if the user is gone.</summary>
    Task<SellerOnboardingResult?> EnsureSellerAsync(int userId);
}
