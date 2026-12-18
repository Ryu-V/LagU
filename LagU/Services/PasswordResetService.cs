using System.Security.Cryptography;
using System.Text;
using System.Net;
using LagU.Data;
using LagU.Models;
using LagU.Services.Abstractions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace LagU.Services;

public class PasswordResetService : IPasswordResetService
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromMinutes(60);

    private readonly AppDbContext _context;
    private readonly IPasswordHasher<AppUser> _hasher;
    private readonly IEmailSender _email;
    private readonly ILogger<PasswordResetService> _logger;

    public PasswordResetService(AppDbContext context, IPasswordHasher<AppUser> hasher,
        IEmailSender email, ILogger<PasswordResetService> logger)
    {
        _context = context;
        _hasher = hasher;
        _email = email;
        _logger = logger;
    }

    public async Task RequestResetAsync(string email, Func<string, string> buildLink)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var user = await _context.AppUser.FirstOrDefaultAsync(u => u.Email.ToLower() == normalized);
        if (user == null) return;   // same outward behaviour as a real account

        // Only the newest link should work.
        var old = await _context.PasswordResetTokens
            .Where(t => t.UserId == user.Id && t.UsedAtUtc == null).ToListAsync();
        foreach (var t in old) t.MarkUsed();

        var rawToken = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        _context.PasswordResetTokens.Add(
            new PasswordResetToken(user.Id, Hash(rawToken), DateTime.UtcNow.Add(TokenLifetime)));
        await _context.SaveChangesAsync();

        var link = buildLink(rawToken);
        var body = $"""
            <div style="font-family:Arial,sans-serif;max-width:480px;margin:auto;color:#1A1A1A">
              <h2 style="color:#6E1E2A">Reset your LagU password</h2>
              <p>Hi {WebUtility.HtmlEncode(user.FirstName)},</p>
              <p>We got a request to reset your password. This link works for 60 minutes and can be used once.</p>
              <p style="margin:28px 0">
                <a href="{link}" style="background:#6E1E2A;color:#fff;padding:12px 22px;border-radius:8px;text-decoration:none;font-weight:600">Choose a new password</a>
              </p>
              <p style="font-size:13px;color:#767676">If you didn't ask for this, you can ignore this email. Your password won't change.</p>
            </div>
            """;

        try
        {
            await _email.SendAsync(user.Email, user.FullName, "Reset your LagU password", body);
        }
        catch (Exception ex)
        {
            // Never reveal send failures to the requester; log for the developer.
            _logger.LogError(ex, "Failed to send password reset email to user {UserId}", user.Id);
        }
    }

    public async Task<bool> IsTokenValidAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token)) return false;
        var hash = Hash(token);
        var now = DateTime.UtcNow;
        return await _context.PasswordResetTokens
            .AnyAsync(t => t.TokenHash == hash && t.UsedAtUtc == null && t.ExpiresAtUtc > now);
    }

    public async Task<OperationResult<AppUser>> ResetPasswordAsync(string token, string newPassword)
    {
        const string invalid = "This reset link is invalid or has expired. Please request a new one.";
        if (string.IsNullOrWhiteSpace(token))
            return OperationResult<AppUser>.Fail(null, invalid);

        var hash = Hash(token);
        var now = DateTime.UtcNow;
        var record = await _context.PasswordResetTokens
            .FirstOrDefaultAsync(t => t.TokenHash == hash && t.UsedAtUtc == null && t.ExpiresAtUtc > now);
        if (record == null)
            return OperationResult<AppUser>.Fail(null, invalid);

        var user = await _context.AppUser.FirstOrDefaultAsync(u => u.Id == record.UserId);
        if (user == null)
            return OperationResult<AppUser>.Fail(null, invalid);

        user.SetPasswordHash(_hasher.HashPassword(user, newPassword));

        // Burn this token and any other outstanding ones for the user.
        var outstanding = await _context.PasswordResetTokens
            .Where(t => t.UserId == user.Id && t.UsedAtUtc == null).ToListAsync();
        foreach (var t in outstanding) t.MarkUsed();

        await _context.SaveChangesAsync();
        return OperationResult<AppUser>.Ok(user);
    }

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
