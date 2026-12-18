using LagU.Data;
using LagU.Models;
using LagU.Services.Abstractions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LagU.Services;

public class AccountService : IAccountService
{
    private readonly AppDbContext _context;
    private readonly IPasswordHasher<AppUser> _hasher;
    private readonly IStallProfileService _stalls;

    public AccountService(AppDbContext context, IPasswordHasher<AppUser> hasher, IStallProfileService stalls)
    {
        _context = context;
        _hasher = hasher;
        _stalls = stalls;
    }

    public async Task<OperationResult<AppUser>> RegisterAsync(RegisterModel model)
    {
        if (model.Role == UserRoles.Seller && string.IsNullOrWhiteSpace(model.StallName))
            return OperationResult<AppUser>.Fail(nameof(model.StallName), "Stall name is required for sellers.");

        var email = model.Email.Trim().ToLowerInvariant();
        if (await _context.AppUser.AnyAsync(u => u.Email.ToLower() == email))
            return OperationResult<AppUser>.Fail(nameof(model.Email), "An account with this email already exists.");

        var user = new AppUser(model.FullName, email, model.Role);
        user.SetPasswordHash(_hasher.HashPassword(user, model.Password));

        _context.AppUser.Add(user);
        await _context.SaveChangesAsync();

        if (user.IsSeller)
            await _stalls.CreateStallAsync(user, model.StallName!.Trim(), model.PrimaryCategory ?? "Food");

        return OperationResult<AppUser>.Ok(user);
    }

    public async Task<OperationResult<AppUser>> AuthenticateAsync(LoginModel model)
    {
        var identifier = model.Identifier.Trim();
        var email = identifier.ToLowerInvariant();

        var user = await _context.AppUser
            .FirstOrDefaultAsync(u => u.FullName == identifier || u.Email.ToLower() == email);

        if (user == null)
            return OperationResult<AppUser>.Fail(null, "Account not found. Please check your name/email or register.");

        var verify = _hasher.VerifyHashedPassword(user, user.PasswordHash, model.Password);
        return verify == PasswordVerificationResult.Failed
            ? OperationResult<AppUser>.Fail(null, "Invalid password.")
            : OperationResult<AppUser>.Ok(user);
    }
}
